using Mat = OpenCvSharp.Mat;
using Rect = OpenCvSharp.Rect;

namespace FaceRecognition;

public partial class Form1 : Form
{
    private record FaceResult(Rect Rect, string Text, Color Color);

    private readonly CameraService camera = new CameraService();
    private readonly FaceRecognizerService recognizer;
    private FaceDetector? detector;
    private readonly System.Windows.Forms.Timer frameTimer = new System.Windows.Forms.Timer { Interval = 40 };

    private int samplesToCapture;
    private int frameCounter;
    private int failedReads;
    private string currentLabel = "";

    private readonly PictureBox pictureBox = new PictureBox();
    private readonly Label statusLabel = new Label();
    private readonly Label lblModel = new Label();
    private readonly Label lblResult = new Label();
    private readonly Button btnStartCamera = new Button();
    private readonly Button btnStopCamera = new Button();
    private readonly Button btnSelectImage = new Button();
    private readonly Button btnCollect = new Button();
    private readonly Button btnTrain = new Button();
    private readonly Button btnClearData = new Button();
    private readonly TextBox txtLabel = new TextBox();
    private readonly NumericUpDown numSamples = new NumericUpDown();
    private readonly NumericUpDown numThreshold = new NumericUpDown();
    private readonly ListBox lstSamples = new ListBox();

    public Form1()
    {
        InitializeComponent();
        BuildInterface();

        string dataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "YMH219-FaceRecognition", "FaceData");
        recognizer = new FaceRecognizerService(dataDir);
        recognizer.Threshold = (double)numThreshold.Value;

        frameTimer.Tick += FrameTimer_Tick;
        Shown += (s, e) => LoadModel();

        RefreshSamples();
        SetStatus("● KAMERA KAPALI", Color.DimGray);
        UpdateButtons();
    }

    // ---------- Arayüz ----------

    private void BuildInterface()
    {
        Text = "Yüz Algılama ve Tanıma - YMH219";
        ClientSize = new Size(1000, 600);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        pictureBox.SetBounds(10, 10, 640, 480);
        pictureBox.BackColor = Color.Black;
        pictureBox.SizeMode = PictureBoxSizeMode.Zoom;
        pictureBox.BorderStyle = BorderStyle.FixedSingle;

        statusLabel.SetBounds(10, 495, 640, 30);
        statusLabel.Font = new Font("Segoe UI", 11, FontStyle.Bold);
        statusLabel.TextAlign = ContentAlignment.MiddleCenter;
        statusLabel.ForeColor = Color.White;

        lblModel.SetBounds(10, 528, 640, 20);
        lblModel.Font = new Font("Segoe UI", 9);

        lblResult.SetBounds(10, 550, 640, 45);
        lblResult.Font = new Font("Segoe UI", 12, FontStyle.Bold);
        lblResult.Text = "Sonuç burada görünecek.";

        // Kamera / görüntü grubu
        var grpSource = new GroupBox { Text = "Kamera / Görüntü" };
        grpSource.SetBounds(665, 10, 325, 110);
        AddButton(grpSource, btnStartCamera, "Kamerayı Başlat", 10, 25, 145, BtnStartCamera_Click);
        AddButton(grpSource, btnStopCamera, "Kamerayı Durdur", 165, 25, 145, BtnStopCamera_Click);
        AddButton(grpSource, btnSelectImage, "Görüntü Seç...", 10, 65, 300, BtnSelectImage_Click);

        // Eğitim grubu
        var grpTrain = new GroupBox { Text = "Örnek Ekleme ve Eğitim" };
        grpTrain.SetBounds(665, 130, 325, 265);

        var lblLabel = new Label { Text = "Etiket (kişi adı):", AutoSize = true, Location = new Point(10, 28) };
        txtLabel.SetBounds(10, 48, 300, 25);
        txtLabel.MaxLength = 30;

        var lblCount = new Label { Text = "Örnek sayısı:", AutoSize = true, Location = new Point(10, 88) };
        numSamples.SetBounds(110, 84, 60, 25);
        numSamples.Minimum = 5;
        numSamples.Maximum = 30;
        numSamples.Value = 10;

        AddButton(grpTrain, btnCollect, "Kameradan Örnek Topla", 10, 115, 300, BtnCollect_Click);
        AddButton(grpTrain, btnTrain, "Modeli Eğit", 10, 157, 145, BtnTrain_Click);
        AddButton(grpTrain, btnClearData, "Verileri Sil", 165, 157, 145, BtnClearData_Click);

        var lblThreshold = new Label { Text = "Eşik (mesafe):", AutoSize = true, Location = new Point(10, 210) };
        numThreshold.SetBounds(110, 206, 70, 25);
        numThreshold.Minimum = 20;
        numThreshold.Maximum = 200;
        numThreshold.Value = 80;
        numThreshold.ValueChanged += (s, e) => recognizer.Threshold = (double)numThreshold.Value;

        var lblHint = new Label
        {
            Text = "Eşik küçüldükçe tanıma sıkılaşır.",
            AutoSize = true,
            Location = new Point(10, 238),
            Font = new Font("Segoe UI", 8)
        };

        grpTrain.Controls.AddRange(new Control[]
        {
            lblLabel, txtLabel, lblCount, numSamples, lblThreshold, numThreshold, lblHint
        });

        // Kayıtlı etiketler
        var lblSamples = new Label
        {
            Text = "Kayıtlı etiketler:",
            AutoSize = true,
            Location = new Point(665, 405),
            Font = new Font("Segoe UI", 10, FontStyle.Bold)
        };
        lstSamples.SetBounds(665, 428, 325, 162);

        Controls.AddRange(new Control[]
        {
            pictureBox, statusLabel, lblModel, lblResult,
            grpSource, grpTrain, lblSamples, lstSamples
        });
    }

    private void AddButton(Control parent, Button button, string text, int x, int y, int width, EventHandler onClick)
    {
        button.Text = text;
        button.SetBounds(x, y, width, 32);
        button.Click += onClick;
        parent.Controls.Add(button);
    }

    private void SetStatus(string text, Color color)
    {
        statusLabel.Text = text;
        statusLabel.BackColor = color;
    }

    private void UpdateButtons()
    {
        bool running = camera.IsRunning;
        btnStartCamera.Enabled = !running;
        btnStopCamera.Enabled = running;
        btnCollect.Enabled = running && detector != null;

        lblModel.Text =
            $"Algılama modeli: {(detector != null ? "hazır" : "YÜKLENEMEDİ")}   |   " +
            $"Tanıma modeli: {(recognizer != null && recognizer.IsTrained ? "eğitildi" : "eğitilmedi")}";
    }

    private void RefreshSamples()
    {
        lstSamples.Items.Clear();
        foreach (var pair in recognizer.GetSampleCounts().OrderBy(p => p.Key))
            lstSamples.Items.Add($"{pair.Key}: {pair.Value} örnek");

        if (lstSamples.Items.Count == 0)
            lstSamples.Items.Add("(henüz örnek yok)");
    }

    // ---------- Model yükleme ----------

    private void LoadModel()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Models", "haarcascade_frontalface_default.xml");
        try
        {
            detector = new FaceDetector(path);
        }
        catch (Exception ex)
        {
            detector = null;
            MessageBox.Show(
                "Yüz algılama model dosyası yüklenemedi.\n\n" +
                "'haarcascade_frontalface_default.xml' dosyasının projedeki 'Models' klasöründe olduğundan ve " +
                "\"Çıkış Dizinine Kopyala\" ayarının açık olduğundan emin olun.\n\n" +
                $"Aranan yol: {path}\nDetay: {ex.Message}",
                "Model bulunamadı", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        // Daha önce kaydedilmiş örnekler varsa modeli otomatik eğit
        try
        {
            if (recognizer.GetSampleCounts().Count(p => p.Value > 0) >= 2)
                recognizer.Train();
        }
        catch (Exception)
        {
            // otomatik eğitim başarısız olursa kullanıcı "Modeli Eğit" ile tekrar deneyebilir
        }

        UpdateButtons();
    }

    // ---------- Kamera ----------

    private void BtnStartCamera_Click(object? sender, EventArgs e)
    {
        if (detector == null)
        {
            MessageBox.Show(
                "Yüz algılama modeli yüklenemediği için kamera başlatılmadı. " +
                "Model dosyasını ekleyip uygulamayı yeniden başlatın.",
                "Model yok", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            camera.Start();
            failedReads = 0;
            frameTimer.Start();
            SetStatus("● KAMERA AÇIK", Color.SeaGreen);
        }
        catch (Exception ex)
        {
            SetStatus("● KAMERA HATASI", Color.Firebrick);
            MessageBox.Show(
                $"Kamera başlatılamadı.\n\n{ex.Message}\n\n" +
                "Windows Ayarlar → Gizlilik ve güvenlik → Kamera bölümünde masaüstü uygulamalarına izin verildiğini de kontrol edin.",
                "Kamera hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        UpdateButtons();
    }

    private void BtnStopCamera_Click(object? sender, EventArgs e) => StopCamera();

    private void StopCamera()
    {
        frameTimer.Stop();
        camera.Stop();
        samplesToCapture = 0;
        SetStatus("● KAMERA KAPALI", Color.DimGray);
        UpdateButtons();
    }

    private void FrameTimer_Tick(object? sender, EventArgs e)
    {
        try
        {
            using var frame = camera.ReadFrame();
            if (frame == null)
            {
                if (++failedReads >= 30)
                {
                    StopCamera();
                    MessageBox.Show("Kameradan görüntü alınamıyor. Kamera bağlantısını kontrol edin.",
                        "Kamera hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                return;
            }

            failedReads = 0;
            ProcessAndShow(frame, live: true);
        }
        catch (Exception ex)
        {
            StopCamera();
            MessageBox.Show($"Kamera görüntüsü işlenirken hata oluştu:\n{ex.Message}", "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ---------- Algılama / tanıma / çizim ----------

    private void ProcessAndShow(Mat image, bool live)
    {
        var results = new List<FaceResult>();

        if (detector == null)
        {
            ShowImage(image, results);
            return;
        }

        using var gray = ImageUtils.ToGray(image);
        Rect[] faces = detector.Detect(gray);
        var texts = new List<string>();

        foreach (var rect in faces)
        {
            string label = "Yüz";
            Color color = Color.LimeGreen;

            if (recognizer.IsTrained)
            {
                using var face = ImageUtils.CropFace(gray, rect);
                var prediction = recognizer.Predict(face);
                double confidence = FaceRecognizerService.ToPercent(prediction.Distance);

                if (prediction.Known)
                {
                    label = $"{prediction.Name} (%{confidence:0})";
                    texts.Add($"Tahmin: {prediction.Name} — Güven: %{confidence:0} (mesafe {prediction.Distance:0.0})");
                }
                else
                {
                    label = "Bilinmiyor";
                    color = Color.OrangeRed;
                    texts.Add($"Tahmin: Bilinmiyor (mesafe {prediction.Distance:0.0}, eşik {recognizer.Threshold:0})");
                }
            }
            else
            {
                texts.Add("Yüz algılandı (tanıma modeli henüz eğitilmedi)");
            }

            results.Add(new FaceResult(rect, label, color));
        }

        lblResult.Text = faces.Length == 0 ? "Yüz algılanmadı." : string.Join("   |   ", texts);

        // Otomatik örnek toplama: her 6 karede bir, karedeki en büyük yüzden
        if (live && samplesToCapture > 0 && faces.Length > 0)
        {
            frameCounter++;
            if (frameCounter % 6 == 0)
                CaptureSample(gray, faces);
        }

        ShowImage(image, results);
    }

    private void CaptureSample(Mat gray, Rect[] faces)
    {
        var largest = faces.OrderByDescending(r => r.Width * r.Height).First();
        using var face = ImageUtils.CropFace(gray, largest);

        try
        {
            recognizer.AddSample(currentLabel, face);
            samplesToCapture--;
            RefreshSamples();

            if (samplesToCapture == 0)
                SetStatus("● KAMERA AÇIK (örnekler toplandı, modeli eğitin)", Color.SeaGreen);
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
        {
            samplesToCapture = 0;
            SetStatus("● KAMERA AÇIK", Color.SeaGreen);
            MessageBox.Show($"Örnek kaydedilemedi:\n{ex.Message}", "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // Çizimi GDI+ ile yapıyoruz; böylece Türkçe karakterler doğru görünür
    private void ShowImage(Mat image, IReadOnlyList<FaceResult> results)
    {
        Bitmap bmp = ImageUtils.ToBitmap(image);


        using (var g = Graphics.FromImage(bmp))
        using (var font = new Font("Segoe UI", 12, FontStyle.Bold))
        {
            foreach (var r in results)
            {
                using var pen = new Pen(r.Color, 3);
                g.DrawRectangle(pen, r.Rect.X, r.Rect.Y, r.Rect.Width, r.Rect.Height);

                SizeF size = g.MeasureString(r.Text, font);
                float textY = Math.Max(0, r.Rect.Y - size.Height - 2);
                using var background = new SolidBrush(r.Color);
                g.FillRectangle(background, r.Rect.X, textY, size.Width, size.Height);
                g.DrawString(r.Text, font, Brushes.Black, r.Rect.X, textY);
            }
        }

        var old = pictureBox.Image;
        pictureBox.Image = bmp;
        old?.Dispose();
    }

    // ---------- Düğmeler ----------

    private void BtnSelectImage_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "Görüntü dosyaları|*.jpg;*.jpeg;*.png;*.bmp|Tüm dosyalar|*.*"
        };
        if (dialog.ShowDialog() != DialogResult.OK) return;

        try
        {
            StopCamera();

            using var original = ImageUtils.LoadColor(dialog.FileName);
            using var image = ImageUtils.LimitWidth(original, 1000);
            ProcessAndShow(image, live: false);

            SetStatus($"● GÖRÜNTÜ: {Path.GetFileName(dialog.FileName)}", Color.SteelBlue);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Görüntü açılamadı:\n{ex.Message}", "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BtnCollect_Click(object? sender, EventArgs e)
    {
        string label = txtLabel.Text.Trim();
        if (label.Length == 0)
        {
            MessageBox.Show("Önce bir etiket (kişi adı) yazın.", "Eksik bilgi",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        currentLabel = label;
        samplesToCapture = (int)numSamples.Value;
        frameCounter = 0;
        SetStatus($"● ÖRNEK TOPLANIYOR: {label} (başınızı hafifçe oynatın)", Color.DarkOrange);
    }

    private void BtnTrain_Click(object? sender, EventArgs e)
    {
        try
        {
            int count = recognizer.Train();
            SetStatus($"● MODEL EĞİTİLDİ ({count} örnek)", Color.SeaGreen);
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(ex.Message, "Eğitim yapılamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Model eğitilirken hata oluştu:\n{ex.Message}", "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        UpdateButtons();
    }

    private void BtnClearData_Click(object? sender, EventArgs e)
    {
        var answer = MessageBox.Show(
            "Kayıtlı tüm yüz örnekleri ve eğitilmiş model silinecek. Devam edilsin mi?",
            "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer != DialogResult.Yes) return;

        try
        {
            samplesToCapture = 0;
            recognizer.ClearAll();
            RefreshSamples();
            SetStatus("● VERİLER SİLİNDİ", Color.DimGray);
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            MessageBox.Show($"Veriler silinemedi:\n{ex.Message}", "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        UpdateButtons();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        frameTimer.Stop();
        camera.Dispose();
        detector?.Dispose();
        recognizer.Dispose();
        pictureBox.Image?.Dispose();
        base.OnFormClosing(e);
    }
}