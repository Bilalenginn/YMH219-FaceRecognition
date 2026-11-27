using OpenCvSharp;
using CvSize = OpenCvSharp.Size;

namespace FaceRecognition;

public static class ImageUtils
{
    public const int FaceSize = 100;

    // Gri tonlamaya çevirir ve kontrastı dengeler
    public static Mat ToGray(Mat frame)
    {
        var gray = new Mat();
        Cv2.CvtColor(frame, gray, ColorConversionCodes.BGR2GRAY);
        Cv2.EqualizeHist(gray, gray);
        return gray;
    }

    // Yüz bölgesini kesip 100x100 boyutuna getirir
    public static Mat CropFace(Mat gray, Rect rect)
    {
        using var roi = new Mat(gray, rect);
        var face = new Mat();
        Cv2.Resize(roi, face, new CvSize(FaceSize, FaceSize));
        return face;
    }

    // Çok büyük resimleri algılamayı yavaşlatmasın diye küçültür
    public static Mat LimitWidth(Mat src, int maxWidth)
    {
        if (src.Width <= maxWidth) return src.Clone();

        double scale = (double)maxWidth / src.Width;
        var dst = new Mat();
        Cv2.Resize(src, dst, new CvSize(maxWidth, (int)(src.Height * scale)));
        return dst;
    }

    // Dosya yolunda Türkçe karakter olsa bile çalışsın diye baytlardan çözülür
    public static Mat LoadColor(string path)
    {
        var mat = TryLoad(path, ImreadModes.Color);
        return mat ?? throw new InvalidDataException("Dosya bir görüntü olarak okunamadı.");
    }

    public static Mat? TryLoad(string path, ImreadModes mode)
    {
        byte[] bytes = File.ReadAllBytes(path);
        var mat = Cv2.ImDecode(bytes, mode);
        if (mat.Empty())
        {
            mat.Dispose();
            return null;
        }
        return mat;
    }
}