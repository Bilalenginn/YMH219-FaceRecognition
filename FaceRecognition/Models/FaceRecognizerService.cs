using OpenCvSharp;
using OpenCvSharp.Face;

namespace FaceRecognition;

public class FaceRecognizerService : IDisposable
{
    private readonly string dataDir;
    private LBPHFaceRecognizer? recognizer;
    private Dictionary<int, string> labelNames = new Dictionary<int, string>();

    public double Threshold { get; set; } = 80;
    public bool IsTrained => recognizer != null && labelNames.Count >= 2;
    public string DataDirectory => dataDir;

    public FaceRecognizerService(string dataDir)
    {
        this.dataDir = dataDir;
        Directory.CreateDirectory(dataDir);
    }

    // Her etiket için kayıtlı örnek sayısı
    public Dictionary<string, int> GetSampleCounts()
    {
        var result = new Dictionary<string, int>();
        foreach (var dir in Directory.GetDirectories(dataDir))
            result[Path.GetFileName(dir)] = Directory.GetFiles(dir, "*.png").Length;
        return result;
    }

    public void AddSample(string label, Mat face)
    {
        string safeLabel = SanitizeLabel(label);
        if (safeLabel.Length == 0)
            throw new ArgumentException("Etiket adı geçersiz.");

        string dir = Path.Combine(dataDir, safeLabel);
        Directory.CreateDirectory(dir);

        string file = Path.Combine(dir, $"{DateTime.Now:yyyyMMdd_HHmmss_fff}.png");
        Cv2.ImEncode(".png", face, out byte[] buffer);
        File.WriteAllBytes(file, buffer);
    }

    // Kayıtlı örneklerle LBPH modelini eğitir, kullanılan örnek sayısını döndürür
    public int Train()
    {
        var images = new List<Mat>();
        var labels = new List<int>();
        var names = new Dictionary<int, string>();

        try
        {
            int id = 0;
            foreach (var dir in Directory.GetDirectories(dataDir).OrderBy(d => d))
            {
                int added = 0;
                foreach (var file in Directory.GetFiles(dir, "*.png"))
                {
                    var img = ImageUtils.TryLoad(file, ImreadModes.Grayscale);
                    if (img == null) continue;

                    images.Add(img);
                    labels.Add(id);
                    added++;
                }

                if (added > 0)
                {
                    names[id] = Path.GetFileName(dir);
                    id++;
                }
            }

            if (names.Count < 2)
                throw new InvalidOperationException(
                    "Tanıma için en az iki farklı etiket (kişi) için örnek eklemelisiniz.");

            var newRecognizer = LBPHFaceRecognizer.Create();
            newRecognizer.Train(images, labels);

            recognizer?.Dispose();
            recognizer = newRecognizer;
            labelNames = names;
            return images.Count;
        }
        finally
        {
            foreach (var img in images) img.Dispose();
        }
    }

    // LBPH'de "mesafe" ne kadar küçükse benzerlik o kadar yüksektir
    public (string Name, double Distance, bool Known) Predict(Mat face)
    {
        if (recognizer == null)
            throw new InvalidOperationException("Model henüz eğitilmedi.");

        recognizer.Predict(face, out int label, out double distance);
        bool known = distance <= Threshold && labelNames.ContainsKey(label);
        return (known ? labelNames[label] : "Bilinmiyor", distance, known);
    }

    public static double ToPercent(double distance) => Math.Clamp(100 - distance, 0, 100);

    public void ClearAll()
    {
        recognizer?.Dispose();
        recognizer = null;
        labelNames.Clear();

        if (Directory.Exists(dataDir))
            Directory.Delete(dataDir, true);
        Directory.CreateDirectory(dataDir);
    }

    private static string SanitizeLabel(string label)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            label = label.Replace(c.ToString(), "");
        return label.Trim();
    }

    public void Dispose() => recognizer?.Dispose();
}