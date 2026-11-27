using OpenCvSharp;
using CvSize = OpenCvSharp.Size;

namespace FaceRecognition;

public class FaceDetector : IDisposable
{
    private readonly CascadeClassifier cascade;

    public FaceDetector(string modelPath)
    {
        if (!File.Exists(modelPath))
            throw new FileNotFoundException("Yüz algılama model dosyası bulunamadı.", modelPath);

        cascade = LoadCascade(modelPath);
    }

    private static CascadeClassifier LoadCascade(string path)
    {
        var c = new CascadeClassifier(path);
        if (!c.Empty()) return c;
        c.Dispose();

        // Yolda Türkçe/özel karakter varsa OpenCV dosyayı açamayabilir: geçici klasöre kopyalayıp dene
        string tempPath = Path.Combine(Path.GetTempPath(), "ymh219_haarcascade_frontalface.xml");
        File.Copy(path, tempPath, true);

        c = new CascadeClassifier(tempPath);
        if (c.Empty())
        {
            c.Dispose();
            throw new InvalidOperationException("Model dosyası yüklenemedi veya bozuk.");
        }
        return c;
    }

    // Gri tonlamalı görüntüdeki yüz dikdörtgenlerini döndürür
    public Rect[] Detect(Mat gray)
    {
        return cascade.DetectMultiScale(gray, 1.1, 5, HaarDetectionTypes.ScaleImage, new CvSize(60, 60));
    }

    public void Dispose() => cascade.Dispose();
}