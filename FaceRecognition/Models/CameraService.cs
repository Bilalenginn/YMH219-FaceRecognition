using OpenCvSharp;

namespace FaceRecognition;

public class CameraService : IDisposable
{
    private VideoCapture? capture;

    public bool IsRunning => capture != null && capture.IsOpened();

    public void Start(int index = 0)
    {
        if (IsRunning) return;

        var cap = new VideoCapture(index, VideoCaptureAPIs.DSHOW);
        if (!cap.IsOpened())
        {
            cap.Dispose();
            throw new InvalidOperationException(
                "Kamera açılamadı. Kameranın takılı olduğundan ve başka bir uygulama tarafından kullanılmadığından emin olun.");
        }

        cap.Set(VideoCaptureProperties.FrameWidth, 640);
        cap.Set(VideoCaptureProperties.FrameHeight, 480);
        capture = cap;
    }

    // Bir kare okur; okunamazsa null döner
    public Mat? ReadFrame()
    {
        if (capture == null) return null;

        var frame = new Mat();
        if (!capture.Read(frame) || frame.Empty())
        {
            frame.Dispose();
            return null;
        }
        return frame;
    }

    public void Stop()
    {
        capture?.Release();
        capture?.Dispose();
        capture = null;
    }

    public void Dispose() => Stop();
}