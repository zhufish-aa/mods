// Offline QA with Effekseer 1.80.8 Linux. Use the editor's own Viewer,
// resource importer, shaders and EffectRecorder. No game or gallery code.
using System;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using Effekseer.GUI;
using Effekseer.swig;

static class Render
{
    const string Library = "libViewer.so";
    const int Width = 800, Height = 450;
    [DllImport(Library)] static extern int glfwInit();
    [DllImport(Library)] static extern IntPtr glfwCreateWindow(int width, int height, string title, IntPtr monitor, IntPtr share);
    [DllImport(Library)] static extern void glfwWindowHint(int hint, int value);
    [DllImport(Library)] static extern void glfwMakeContextCurrent(IntPtr window);
    [DllImport(Library)] static extern void glfwDestroyWindow(IntPtr window);
    [DllImport(Library)] static extern void glfwTerminate();
    [DllImport("libGL.so.1")] static extern IntPtr glGetString(uint name);

    static void Require(bool valid, string message)
    {
        if (!valid) throw new InvalidOperationException(message);
    }

    // The generated C# wrapper has no public element setter in 1.80.8.
    static Matrix44F Matrix(params float[] values)
    {
        Require(values.Length == 16, "Expected 4x4");
        var matrix = new Matrix44F();
        var getPtr = typeof(Matrix44F).GetMethod("getCPtr", BindingFlags.Static | BindingFlags.NonPublic);
        var handle = (HandleRef)getPtr.Invoke(null, new object[]{matrix});
        Marshal.Copy(values, 0, handle.Handle, 16);
        return matrix;
    }

    static void Take(HardwareDevice hardware, Viewer view, string row)
    {
        var fields = row.Split('\t');
        string name = fields[0], stem = fields[1];
        int frames = int.Parse(fields[2]);
        float zoom = float.Parse(fields[3]), x = float.Parse(fields[4]), y = float.Parse(fields[5]);
        Require(Effekseer.Core.LoadFrom(name), name);
        Require(view.LoadEffectFunc() && view.CurrentEffect != null, "Editor import failed for " + name);
        view.PlayViewer();
        Require(view.IsPlaying, "Viewer did not start");
        for (int t = 1; t < frames; t++) view.StepViewer(1, false);
        view.StopViewer();
        var setting = (EffectSetting)typeof(Viewer)
            .GetField("effectSetting", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(view);
        using var camera = Matrix(1,0,0,0, 0,1,0,0, 0,0,1,0, -x,-y,-50,1);
        using var projection = Matrix(zoom/8,0,0,0, 0,zoom*2/9,0,0, 0,0,-2/189.9f,0, 0,0,-190.1f/189.9f,1);
        using var par = new EffectRendererParameter {
            CameraPosition = new Vector3F(x,y,50), CameraFrontDirection = new Vector3F(0,0,-1),
            CameraMatrix = camera, ProjectionMatrix = projection,
            LightDirection = new Vector3F(1,1,1), LightColor = new Color(215,215,215,255),
            LightAmbientColor = new Color(40,40,40,255), BackgroundColor = new Color(14,25,36,255),
            IsGroundShown = false
        };
        using var spec = new RecordingParameter {
            RecordingMode = RecordingModeType.Sprite, Count = frames, OffsetFrame = 0,
            Freq = 1, Scale = 1, HorizontalCount = 1, Transparence = TransparenceType.None
        };
        spec.SetPath(stem);
        spec.SetExt(".png");
        using var behavior = new ViewerEffectBehavior {
            CountX = 1, CountY = 1, CountZ = 1,
            AllColorR = 255, AllColorG = 255, AllColorB = 255, AllColorA = 255,
            ScaleX = 1, ScaleY = 1, ScaleZ = 1, PlaybackSpeed = 1,
            RemovedTime = frames + 100, TimeSpan = frames + 100
        };
        using var ext = new ViewerExternalModelVector();
        using var post = new PostEffectParameter { BloomEnabled = false };
        using var size = new Vector2I(Width,Height);
        using var rec = new EffectRecorder();
        Require(rec.Begin(15360,par,size,hardware.GraphicsDevice,setting,spec,size,
            false,behavior,ext,post,view.CurrentEffect), "Recorder refused " + name);
        for (int i=0; i<=frames+2 && !rec.IsCompleted(); i++)
            Require(rec.Step(1), "Failed on " + name + " at " + i);
        Require(rec.IsCompleted() && rec.End(), "Incomplete export");
        Console.WriteLine("Recorded " + name + " " + frames);
    }

    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        Require(glfwInit() != 0, "Cannot open the X display");
        glfwWindowHint(0x00020004, 0); // hidden
        glfwWindowHint(0x00022002, 3); // GL 3.3
        glfwWindowHint(0x00022003, 3);
        var window = glfwCreateWindow(Width, Height, "Crest QA", IntPtr.Zero, IntPtr.Zero);
        Require(window != IntPtr.Zero, "No OpenGL context");
        glfwMakeContextCurrent(window);
        Console.WriteLine("OpenGL " + Marshal.PtrToStringUTF8(glGetString(0x1F01)));
        IO.Initialize();
        Effekseer.Core.Initialize("en");
        using (var hardware = new HardwareDevice()) {
            Require(hardware.Initialize(window, Width, Height, DeviceType.OpenGL), "Device initialization failed");
            var view = new Viewer(hardware);
            Require(view.Initialize(DeviceType.OpenGL), "Viewer initialization failed");
            try {
                foreach (string row in System.IO.File.ReadLines(args[0])) Take(hardware, view, row);
            } finally {
                view.HideViewer();
            }
        }
        IO.Terminate();
        glfwDestroyWindow(window);
        glfwTerminate();
    }
}
