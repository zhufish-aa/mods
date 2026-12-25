#pragma once
#include <d3d11_1.h>
#include <d3dcompiler.h>
#include <wrl/client.h>
#include <array>
#include <stdexcept>
#include <string>
#include <cmath>
#include "FullScreenVS.h"
#include "initialize.h"
#include "resolve.h"
#include "resolveMS.h"

using Microsoft::WRL::ComPtr;
inline void check(HRESULT hr) {
    if (FAILED(hr)) {
        char s[40];
        sprintf_s(s, "D3D11 HRESULT 0x%08lx", hr);
        throw std::runtime_error(s);
    }
}

struct Surface {
    ComPtr<ID3D11Texture2D> tex;
    ComPtr<ID3D11ShaderResourceView> srv;
    ComPtr<ID3D11RenderTargetView> rtv;
    void create(ID3D11Device* device, UINT w, UINT h, DXGI_FORMAT format, bool target, UINT samples=1, UINT quality=0) {
        D3D11_TEXTURE2D_DESC d{};
        d.Width=w; d.Height=h; d.ArraySize=d.MipLevels=1; d.SampleDesc.Count=samples;
        d.Format=format; d.SampleDesc.Quality=quality;
        d.BindFlags=D3D11_BIND_SHADER_RESOURCE | (target ? D3D11_BIND_RENDER_TARGET : 0);
        check(device->CreateTexture2D(&d,nullptr,&tex));
        check(device->CreateShaderResourceView(tex.Get(),nullptr,&srv));
        if (target) check(device->CreateRenderTargetView(tex.Get(),nullptr,&rtv));
    }
};

// Swap the complete immediate-context pipeline, including bindings invisible to FNA.
// Never mutate GraphicsDevice state, or leave the host RTV in our context state.
struct Isolated {
    ID3D11DeviceContext1* ctx;
    ComPtr<ID3DDeviceContextState> host;
    Isolated(ID3D11DeviceContext1* c, ID3DDeviceContextState* own) : ctx(c) {
        ctx->SwapDeviceContextState(own,&host);
    }
    ~Isolated() {
        ctx->ClearState();
        ctx->SwapDeviceContextState(host.Get(),nullptr);
    }
};

struct Timer {
    ComPtr<ID3D11Query> frequency, start, end;
    bool pending=false;
    bool begin(ID3D11Device1* dev, ID3D11DeviceContext1* ctx, float& ms) {
        if (!frequency) {
            D3D11_QUERY_DESC q{D3D11_QUERY_TIMESTAMP_DISJOINT,0};
            if(FAILED(dev->CreateQuery(&q,&frequency))) return false;
            q.Query=D3D11_QUERY_TIMESTAMP;
            check(dev->CreateQuery(&q,&start));
            check(dev->CreateQuery(&q,&end));
        }
        if (pending) {
            D3D11_QUERY_DATA_TIMESTAMP_DISJOINT data{};
            UINT64 a,b;
            constexpr UINT noWait=D3D11_ASYNC_GETDATA_DONOTFLUSH;
            if(ctx->GetData(frequency.Get(),&data,sizeof(data),noWait)!=S_OK ||
               ctx->GetData(start.Get(),&a,sizeof(a),noWait)!=S_OK ||
               ctx->GetData(end.Get(),&b,sizeof(b),noWait)!=S_OK) return false;
            if(!data.Disjoint && data.Frequency) ms=float(1000.0*(b-a)/data.Frequency);
        }
        ctx->Begin(frequency.Get());
        ctx->End(start.Get());
        return true;
    }
    void finish(ID3D11DeviceContext1* ctx) {
        ctx->End(end.Get());
        ctx->End(frequency.Get());
        pending=true;
    }
};

struct Graphics {
    ComPtr<ID3D11Device1> device;
    ComPtr<ID3D11DeviceContext1> ctx;
    ComPtr<ID3DDeviceContextState> own;
    ComPtr<ID3D11VertexShader> vs;
    ComPtr<ID3D11PixelShader> initialize, resolve, resolveMS;
    ComPtr<ID3D11Buffer> constants;
    ComPtr<ID3D11DepthStencilView> depth;
    Surface scene, work, distortion, editorOutput;
    UINT samples=1;
    UINT editorQuality=0;
    bool supportsAA=false;
    struct Pass {
        float width,height,w,h,x,y;
        int background,linear,srgb,sdr,protect,editor;
    } pass{};
    DXGI_FORMAT format=DXGI_FORMAT_UNKNOWN;
    std::array<Timer,4> queries;
    unsigned queryIndex=0;
    float gpuMs=-1;

    Graphics(ID3D11Device* d, ID3D11DeviceContext* c) {
        check(d->QueryInterface(IID_PPV_ARGS(&device)));
        check(c->QueryInterface(IID_PPV_ARGS(&ctx)));
        UINT color=0,depthLevels=0;
        supportsAA=SUCCEEDED(d->CheckMultisampleQualityLevels(DXGI_FORMAT_R16G16B16A16_FLOAT,4,&color)) && color>0
            && SUCCEEDED(d->CheckMultisampleQualityLevels(DXGI_FORMAT_D24_UNORM_S8_UINT,4,&depthLevels)) && depthLevels>0;
        if(supportsAA)editorQuality=(color<depthLevels?color:depthLevels)-1;
        const auto level=device->GetFeatureLevel();
        if(level < D3D_FEATURE_LEVEL_11_0) throw std::runtime_error("D3D feature level 11 required");
        check(device->CreateDeviceContextState(0,&level,1,D3D11_SDK_VERSION,__uuidof(ID3D11Device),nullptr,&own));
        check(d->CreateVertexShader(FullScreenVSCode,sizeof(FullScreenVSCode),nullptr,&vs));
        check(d->CreatePixelShader(initializeCode,sizeof(initializeCode),nullptr,&initialize));
        check(d->CreatePixelShader(resolveCode,sizeof(resolveCode),nullptr,&resolve));
        check(d->CreatePixelShader(resolveMSCode,sizeof(resolveMSCode),nullptr,&resolveMS));
        D3D11_BUFFER_DESC cb{};
        cb.ByteWidth=sizeof(Pass); cb.BindFlags=D3D11_BIND_CONSTANT_BUFFER;
        check(d->CreateBuffer(&cb,nullptr,&constants));
    }
    void resize(Pass next, DXGI_FORMAT fmt, bool antialias) {
        UINT required=antialias && supportsAA ? 4 : 1;
        if(pass.width!=next.width || pass.height!=next.height || pass.w!=next.w || pass.h!=next.h || format!=fmt || samples!=required) {
            UINT w=UINT(next.w),h=UINT(next.h);
            scene.create(device.Get(),UINT(next.width),UINT(next.height),fmt,false);
            samples=required;
            UINT quality=next.editor && samples>1 ? editorQuality : 0;
            work.create(device.Get(),w,h,DXGI_FORMAT_R16G16B16A16_FLOAT,true,samples,quality);
            editorOutput={};
            if(next.editor && samples>1)editorOutput.create(device.Get(),w,h,DXGI_FORMAT_R16G16B16A16_FLOAT,false);
            distortion={};
            D3D11_TEXTURE2D_DESC d{};
            d.Width=w; d.Height=h; d.MipLevels=d.ArraySize=1; d.SampleDesc.Count=samples;
            d.SampleDesc.Quality=quality;
            d.Format=DXGI_FORMAT_D24_UNORM_S8_UINT; d.BindFlags=D3D11_BIND_DEPTH_STENCIL;
            ComPtr<ID3D11Texture2D> texture;
            check(device->CreateTexture2D(&d,nullptr,&texture));
            check(device->CreateDepthStencilView(texture.Get(),nullptr,&depth));
            format=fmt;
        }
        pass=next;
        ctx->UpdateSubresource(constants.Get(),0,nullptr,&pass,0,0);
    }
    void blit(ID3D11RenderTargetView* dest, const D3D11_VIEWPORT& viewport, bool final) {
        ctx->ClearState();
        ctx->OMSetRenderTargets(1,&dest,nullptr);
        ctx->RSSetViewports(1,&viewport);
        ctx->IASetPrimitiveTopology(D3D11_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
        ctx->VSSetShader(vs.Get(),nullptr,0);
        bool directMS=samples>1 && !pass.editor;
        auto* output=editorOutput.srv?editorOutput.srv.Get():work.srv.Get();
        ctx->PSSetShader(!final ? initialize.Get() : directMS ? resolveMS.Get() : resolve.Get(),nullptr,0);
        ctx->PSSetConstantBuffers(0,1,constants.GetAddressOf());
        ID3D11ShaderResourceView* sources[]={scene.srv.Get(),final && !directMS ? output : nullptr,
                                            final && directMS ? output : nullptr};
        ctx->PSSetShaderResources(0,3,sources);
        ctx->Draw(3,0);
    }
};
