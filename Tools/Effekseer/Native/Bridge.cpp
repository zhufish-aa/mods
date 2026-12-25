#include "Graphics.h"
#include <Effekseer.h>
#include <EffekseerRendererDX11.h>
#include <EffekseerRendererCommon/TextureLoader.h>
#include <unordered_map>
#include <algorithm>
#include <memory>
#include <vector>

namespace E = Effekseer;
namespace DX = EffekseerRendererDX11;
thread_local int diagnosticBlend=-1;
thread_local bool initializingEditor=false;
#define API extern "C" __declspec(dllexport)

// ABI v0 of FNA3D 23.10 FNA3D_SysRenderer.h. The union is always 64 bytes.
// Borrow the live device. Never assume a renderer from the name GLDevice.
struct SystemRenderer {
    uint32_t version, type;
    ID3D11Device* device;
    ID3D11DeviceContext* context;
    uint8_t reserved[48];
};
static_assert(sizeof(SystemRenderer)==72);
using Read = void* (*)(const char16_t*,int*);
struct Reader final : E::FileReader {
    void* bytes;
    int size,offset=0;
    Reader(void* data,int len) : bytes(data),size(len) {}
    ~Reader() override { CoTaskMemFree(bytes); }
    size_t Read(void* dest,size_t n) override {
        n=std::min(n,size_t(size-offset));
        memcpy(dest,static_cast<char*>(bytes)+offset,n);
        offset+=int(n);
        return n;
    }
    void Seek(int p) override { offset=std::clamp(p,0,size); }
    int GetPosition() const override { return offset; }
    size_t GetLength() const override { return size; }
};
struct Files final : E::FileInterface {
    Read read;
    explicit Files(Read r) : read(r) {}
    E::FileReaderRef OpenRead(const char16_t* path) override {
        int n=0;
        void* p=read(path,&n);
        if(!p) return nullptr;
        return E::MakeRefPtr<Reader>(p,n);
    }
    E::FileWriterRef OpenWrite(const char16_t*) override { return nullptr; }
};

struct Background final : EffekseerRenderer::DistortingCallback {
    Graphics& g;
    explicit Background(Graphics& gfx) : g(gfx) {}
    bool OnDistorting(EffekseerRenderer::Renderer* renderer) override {
        if(!g.distortion.tex) {
            g.distortion.create(g.device.Get(),UINT(g.pass.w),UINT(g.pass.h),DXGI_FORMAT_R16G16B16A16_FLOAT,false);
            renderer->SetBackground(DX::CreateTexture(renderer->GetGraphicsDevice(),g.distortion.srv.Get(),nullptr,nullptr));
        }
        if(g.samples>1)
            g.ctx->ResolveSubresource(g.distortion.tex.Get(),0,g.work.tex.Get(),0,DXGI_FORMAT_R16G16B16A16_FLOAT);
        else
            g.ctx->CopyResource(g.distortion.tex.Get(),g.work.tex.Get());
        return true;
    }
};

struct Frame {
    float x,y,xx,xy,yx,yy,tx,ty,ratio;
    int background, blend, antialias, protect;
};
struct Item { int handle; float units; };
struct Stats { int width,height,calls; float milliseconds; };
struct Runtime : Graphics {
    DX::RendererRef renderer;
    E::ManagerRef manager;
    E::FileInterfaceRef files;
    std::unordered_map<int,E::EffectRef> effects;
    std::vector<E::Handle> firstFrame;
    bool linear, editor;
    double ticks=0;
    Runtime(SystemRenderer& sys, Read read, bool useLinear, bool matchEditor) :
        Graphics(sys.device,sys.context),linear(useLinear),editor(matchEditor) {
        Isolated scope(ctx.Get(),own.Get());
        struct ShaderSelection {
            bool previous=initializingEditor;
            ~ShaderSelection(){ initializingEditor=previous; }
        } selection;
        initializingEditor=editor;
        renderer=DX::Renderer::Create(device.Get(),ctx.Get(),8192,D3D11_COMPARISON_LESS_EQUAL,true);
        manager=E::Manager::Create(32768);
        if(!renderer || !manager) throw std::runtime_error("Effekseer initialization failed");
        if(editor) {
            renderer->SetLightDirection({1,1,1});
            renderer->SetLightColor({215,215,215,255});
            renderer->SetLightAmbientColor({40,40,40,255});
        }
        renderer->SetRestorationOfStatesFlag(false);
        renderer->SetDistortingCallback(new Background(*this));
        manager->SetSpriteRenderer(renderer->CreateSpriteRenderer());
        manager->SetRibbonRenderer(renderer->CreateRibbonRenderer());
        manager->SetTrackRenderer(renderer->CreateTrackRenderer());
        manager->SetRingRenderer(renderer->CreateRingRenderer());
        manager->SetModelRenderer(renderer->CreateModelRenderer());
        files=E::MakeRefPtr<Files>(read);
        manager->SetTextureLoader(EffekseerRenderer::CreateTextureLoader(renderer->GetGraphicsDevice(),files,
            linear ? E::ColorSpaceType::Linear : E::ColorSpaceType::Gamma));
        manager->SetModelLoader(renderer->CreateModelLoader(files));
        manager->SetMaterialLoader(renderer->CreateMaterialLoader(files));
        manager->SetCurveLoader(E::MakeRefPtr<E::CurveLoader>(files));
    }
    int load(int key,const char16_t* path) {
        Isolated scope(ctx.Get(),own.Get());
        auto bytes=files->OpenRead(path);
        if(!bytes) throw std::runtime_error("Project not found in .efkpack");
        std::u16string dir(path);
        dir.resize(dir.find_last_of(u'/')+1);
        auto* raw=static_cast<Reader*>(bytes.Get());
        auto effect=E::Effect::Create(manager,raw->bytes,raw->size,1,dir.c_str());
        if(!effect) throw std::runtime_error("Invalid .efkefc runtime data");
#define VERIFY(name) for(int i=0;i<effect->Get##name##Count();i++) if(!effect->Get##name(i)) { \
            const auto* p=effect->Get##name##Path(i); char utf8[1024]{}; \
            WideCharToMultiByte(CP_UTF8,0,reinterpret_cast<const wchar_t*>(p),-1,utf8,sizeof(utf8),nullptr,nullptr); \
            throw std::runtime_error(std::string("Failed " #name ": ")+utf8); }
        VERIFY(ColorImage)
        VERIFY(NormalImage)
        VERIFY(DistortionImage)
        VERIFY(Model)
        VERIFY(Material)
        VERIFY(Curve)
#undef VERIFY
        effects.emplace(key,effect);
        return 1;
    }
    void drawBatch(const Frame& f, const Item* items, int count) {
        // Keep simulations in the project's units. Camera translation is relative to Terraria's
        // floating point screen position. The game view matrix is applied once in projection.
        for(int i=0;i<count;) {
            const float u=items[i].units;
            const float cx=editor?pass.width*.5f:0, cy=editor?pass.height*.5f:0;
            const float x=(f.x+cx)/u, y=-(f.y+cy)/u;
            E::Matrix44 view,proj;
            // This camera is axis-aligned. LookAtRH uses an approximate reciprocal
            // square root which slightly rescales even the canonical unit axes.
            if(editor)view.Translation(-x,-y,-50);
            else view.LookAtRH({x,y,50},{x,y,0},{0,1,0});
            proj.OrthographicRH(pass.width/u,pass.height/u,.1f,190);
            proj.Values[0][0]= 2*u*f.xx/pass.width;
            proj.Values[0][1]=-2*u*f.xy/pass.height;
            proj.Values[1][0]=-2*u*f.yx/pass.width;
            proj.Values[1][1]= 2*u*f.yy/pass.height;
            proj.Values[3][0]= 2*(f.tx+cx*f.xx+cy*f.yx)/pass.width-1;
            proj.Values[3][1]= 1-2*(f.ty+cx*f.xy+cy*f.yy)/pass.height;
            renderer->SetCameraMatrix(view);
            renderer->SetProjectionMatrix(proj);
            renderer->BeginRendering();
            E::Manager::DrawParameter dp;
            dp.ViewProjectionMatrix=renderer->GetCameraProjectionMatrix();
            dp.CameraPosition={x,y,50}; dp.CameraFrontDirection={0,0,-1};
            dp.ZNear=.1f; dp.ZFar=190;
            do { manager->DrawHandle(items[i++].handle,dp); } while(i<count && items[i].units==u);
            renderer->EndRendering();
        }
    }
    void draw(const Frame& f,const Item* items,int count,Stats& stats) {
        ComPtr<ID3D11RenderTargetView> target;
        ctx->OMGetRenderTargets(1,&target,nullptr);
        if(!target) throw std::runtime_error("Missing FNA render target");
        D3D11_RENDER_TARGET_VIEW_DESC rt;
        target->GetDesc(&rt);
        ComPtr<ID3D11Resource> resource;
        target->GetResource(&resource);
        ComPtr<ID3D11Texture2D> texture;
        check(resource.As(&texture));
        D3D11_TEXTURE2D_DESC desc;
        texture->GetDesc(&desc);
        UINT n=1;
        D3D11_VIEWPORT v{};
        ctx->RSGetViewports(&n,&v);
        if(!n || v.Width<1 || v.Height<1) return;
        if(rt.ViewDimension!=D3D11_RTV_DIMENSION_TEXTURE2D && rt.ViewDimension!=D3D11_RTV_DIMENSION_TEXTURE2DMS)
            throw std::runtime_error("Unsupported target dimension");
        if(v.TopLeftX<0 || v.TopLeftY<0 || v.TopLeftX+v.Width>desc.Width || v.TopLeftY+v.Height>desc.Height)
            throw std::runtime_error("Invalid viewport");
        bool srgb=rt.Format==DXGI_FORMAT_R8G8B8A8_UNORM_SRGB || rt.Format==DXGI_FORMAT_B8G8R8A8_UNORM_SRGB;
        Isolated scope(ctx.Get(),own.Get());
        float ratio=std::min(f.ratio,16384.f/std::max(v.Width,v.Height));
        bool sdr=srgb || rt.Format==DXGI_FORMAT_R8G8B8A8_UNORM || rt.Format==DXGI_FORMAT_B8G8R8A8_UNORM;
        // The editor averages unclipped HDR samples before the SDR conversion.
        bool protect=!editor && f.protect && sdr && !linear && !f.background && f.blend<0;
        Pass p{v.Width,v.Height,roundf(v.Width*ratio),roundf(v.Height*ratio),
               v.TopLeftX,v.TopLeftY,f.background,int(linear),int(srgb),int(sdr&&!editor),int(protect),int(editor)};
        resize(p,rt.Format,f.antialias!=0 && p.width==p.w && p.height==p.h);
        Timer& timer=queries[queryIndex++%queries.size()];
        bool timed=timer.begin(device.Get(),ctx.Get(),gpuMs);
        if(desc.SampleDesc.Count>1) {
            if(v.Width!=desc.Width || v.Height!=desc.Height) throw std::runtime_error("Partial MSAA viewport");
            ctx->ResolveSubresource(scene.tex.Get(),0,texture.Get(),0,rt.Format);
        } else {
            D3D11_BOX box{UINT(p.x),UINT(p.y),0,UINT(p.x+p.width),UINT(p.y+p.height),1};
            ctx->CopySubresourceRegion(scene.tex.Get(),0,0,0,0,texture.Get(),rt.Texture2D.MipSlice,&box);
        }
        D3D11_VIEWPORT hi{0,0,p.w,p.h,0,1};
        blit(work.rtv.Get(),hi,false);
        ctx->ClearState();
        ctx->RSSetViewports(1,&hi);
        ctx->OMSetRenderTargets(1,work.rtv.GetAddressOf(),depth.Get());
        ctx->ClearDepthStencilView(depth.Get(),D3D11_CLEAR_DEPTH|D3D11_CLEAR_STENCIL,1,0);
        renderer->ResetDrawCallCount();
        renderer->SetTime(float(ticks/60.0));
        diagnosticBlend=f.blend;
        drawBatch(f,items,count);
        // The editor resolves to a single-sample FP16 texture before display.
        if(editorOutput.tex){
            ctx->OMSetRenderTargets(0,nullptr,nullptr);
            ctx->ResolveSubresource(editorOutput.tex.Get(),0,work.tex.Get(),0,DXGI_FORMAT_R16G16B16A16_FLOAT);
        }
        blit(target.Get(),v,true);
        if(timed) timer.finish(ctx.Get());
        stats={int(p.w),int(p.h),renderer->GetDrawCallCount(),gpuMs};
    }
};

static thread_local std::string errorText;
#define GUARD(failure) catch(const std::exception& e){ errorText=e.what(); return failure; } \
                       catch(...){ errorText="Unexpected native error"; return failure; }
API const char* fxError() { return errorText.c_str(); }
API Runtime* fxCreate(void* fna, Read read,int linear,int editor) try {
    auto module=GetModuleHandleW(L"FNA3D.dll");
    using Query=void(*)(void*,SystemRenderer*);
    auto query=module ? reinterpret_cast<Query>(GetProcAddress(module,"FNA3D_GetSysRendererEXT")) : nullptr;
    if(!fna || !query) throw std::runtime_error("FNA3D_GetSysRendererEXT unavailable");
    SystemRenderer sys{};
    query(fna,&sys);
    if(sys.version!=0 || sys.type!=2 || !sys.context || !sys.device)
        throw std::runtime_error("Expected D3D11, FNA3D renderer type = "+std::to_string(sys.type));
    return new Runtime(sys,read,linear!=0,editor!=0);
} GUARD(nullptr)
API void fxDestroy(Runtime* r) { delete r; }
API int fxLoad(Runtime* r,int key,const char16_t* path) try { return r->load(key,path); } GUARD(0)
API int fxPlay(Runtime* r,int key,int seed,int start) try {
    int h=r->manager->Play(r->effects.at(key),E::Vector3D(),start);
    if(h<0) throw std::runtime_error("Effekseer instance pool exhausted");
    r->manager->SetRandomSeed(h,seed);
    // EffectRecorder initializes at delta 0 before its first rendered frame.
    // Only new handles get this initial step. Existing particles keep advancing.
    if(r->editor){
        r->firstFrame.push_back(h);
        r->manager->SetTimeScaleByHandle(h,0);
    }
    return h;
} GUARD(-1)
API int fxTick(Runtime* r,float dt) try {
    r->manager->Update(dt);
    for(auto h:r->firstFrame) r->manager->SetTimeScaleByHandle(h,1);
    r->firstFrame.clear();
    r->ticks+=dt;
    return r->manager->GetTotalInstanceCount();
} GUARD(-1)
API int fxDraw(Runtime* r,const Frame* f,const Item* items,int count,Stats* stats) try {
    r->draw(*f,items,count,*stats);
    return 1;
} GUARD(0)
API int fxAlive(Runtime* r,int h) { return r->manager->Exists(h); }
API void fxStop(Runtime* r,int h,int root) { if(root) r->manager->StopRoot(h); else r->manager->StopEffect(h); }
API void fxSeed(Runtime* r,int h,int seed) { r->manager->SetRandomSeed(h,seed); }
API void fxSpeed(Runtime* r,int h,float speed) { r->manager->SetSpeed(h,speed); }
API void fxColor(Runtime* r,int h,uint32_t rgba) { r->manager->SetAllColor(h,E::Color(uint8_t(rgba),uint8_t(rgba>>8),uint8_t(rgba>>16),uint8_t(rgba>>24))); }
API void fxMove(Runtime* r,int h,float x,float y) { r->manager->SetLocation(h,x,-y,0); }
API void fxRotate(Runtime* r,int h,float angle) { r->manager->SetRotation(h,0,0,-angle); }
API void fxScale(Runtime* r,int h,float x,float y,float z) { r->manager->SetScale(h,x,y,z); }
