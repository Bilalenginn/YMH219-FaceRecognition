# YMH219-FaceRecognition

Windows Forms ve C# ile geliştirilmiş, **OpenCvSharp** kullanan bir yüz algılama ve tanıma uygulaması. Kameradan veya seçilen bir görüntü dosyasından yüzleri algılar, kullanıcının kendi eklediği gönüllü örneklerle eğitilen basit bir model ile etiketler ve güven skorunu gösterir. Nesne Tabanlı Programlama (YMH219) dersi ek uygulama ödevi kapsamında hazırlanmıştır.

**Öğrenci:** Bilal Engin

## Kapsam ve Gizlilik Notu

Bu çalışma yalnızca **ders kapsamında, yerel ve gönüllü örneklerle** yapılmıştır.

- Örnek görüntüleri yalnızca kullanıcı bilerek "Kameradan Örnek Topla" düğmesine bastığında kaydedilir.
- Kaydedilen yüz örnekleri bu depoya **eklenmez**; bilgisayarda `Belgelerim\YMH219-FaceRecognition\FaceData` klasöründe yerel olarak tutulur ve "Verileri Sil" düğmesiyle tamamen silinebilir.
- Kamuya açık alanlarda kimlik takibi, gizli görüntü toplama veya uzaktan izleme amacı yoktur; hiçbir veri ağ üzerinden gönderilmez.

## Kullanılan Teknolojiler

- C# / .NET 8 (Windows Forms), Visual Studio 2022
- NuGet paketleri:
  - `OpenCvSharp4`
  - `OpenCvSharp4.runtime.win` (Windows yerel OpenCV kütüphaneleri)
- **Yüz algılama:** Haar Cascade sınıflandırıcısı (`haarcascade_frontalface_default.xml`, OpenCV'nin hazır modeli)
- **Yüz tanıma:** LBPH (Local Binary Patterns Histograms) yüz tanıyıcı

## Kurulum ve Çalıştırma

1. Depoyu klonlayın:
   ```
   git clone https://github.com/KULLANICI_ADI/YMH219-FaceRecognition.git
   ```
2. `YMH219-FaceRecognition.sln` dosyasını Visual Studio 2022 ile açın. NuGet paketleri otomatik geri yüklenir.
3. `Models/haarcascade_frontalface_default.xml` dosyasının projede bulunduğundan emin olun (depoya dahildir, derleme sırasında çıkış klasörüne kopyalanır).
4. **F5** ile çalıştırın.

Kamera için Windows **Ayarlar → Gizlilik ve güvenlik → Kamera** bölümünde masaüstü uygulamalarına erişim açık olmalıdır.

## Kullanım

1. **Kamerayı Başlat** ile kamerayı açın. Algılanan yüzler dikdörtgenle işaretlenir.
2. **Etiket** kutusuna bir ad yazın (ör. `Ali`) ve **Kameradan Örnek Topla**'ya basın. Kameraya bakarken başınızı hafifçe oynatın; uygulama otomatik olarak yüz örnekleri kaydeder.
3. İkinci bir etiket için (başka bir gönüllü ya da aynı kişinin farklı bir hali) 2. adımı tekrarlayın. Tanıma için **en az iki etiket** gerekir.
4. **Modeli Eğit**'e basın.
5. Kamera karşısına geçin: yüzün üzerinde tahmin edilen etiket ve güven skoru görünür. Tanınmayan yüzler "Bilinmiyor" olarak işaretlenir.
6. **Görüntü Seç...** ile bilgisayardan bir fotoğraf açıp aynı algılama/tanıma işlemini dosya üzerinde de deneyebilirsiniz.

| Kontrol | İşlev |
|---|---|
| Kamerayı Başlat / Durdur | Kamerayı açar veya kapatır |
| Görüntü Seç... | Dosyadan resim açar, yüzleri algılar ve tanır |
| Kameradan Örnek Topla | Seçilen etiket için belirtilen sayıda yüz örneği kaydeder |
| Modeli Eğit | Kayıtlı örneklerle LBPH modelini eğitir |
| Verileri Sil | Tüm kayıtlı örnekleri ve modeli siler |
| Eşik (mesafe) | Tanıma sıkılığı: küçüldükçe uygulama daha az yüzü "tanır" |

## Temel Özellikler

- Kamera görüntüsünün veya seçilen resmin uygulama içinde gösterilmesi
- Algılanan yüz bölgelerinin dikdörtgenle işaretlenmesi, **aynı karedeki birden fazla yüzün** işaretlenmesi
- En az iki etiketle LBPH tabanlı tanıma, etiket ve güven skorunun arayüzde ve yüzün üzerinde gösterilmesi
- Uygulama içinden eğitim verisi toplama (basit veri ekleme ekranı)
- Tanıma eşiğinin arayüzden ayarlanabilmesi
- Kamera açılamadığında, model dosyası bulunamadığında veya görüntü okunamadığında uygulamanın kapanmadan kullanıcıyı bilgilendirmesi
- Kayıtlı örneklerin ve etiket sayılarının listelenmesi; uygulama yeniden açılınca kayıtlı örneklerle modelin otomatik eğitilmesi

## Proje Yapısı

| Dosya | Açıklama |
|---|---|
| `CameraService.cs` | `VideoCapture` sarmalayıcısı: kamera açma, kare okuma, kapatma |
| `FaceDetector.cs` | Haar Cascade ile yüz algılama |
| `FaceRecognizerService.cs` | Örnek kaydetme, LBPH modelini eğitme ve tahmin |
| `ImageUtils.cs` | Gri tonlama, yüz kırpma/boyutlandırma, dosya okuma ve Mat → Bitmap dönüşümü yardımcıları |
| `Form1.cs` | Arayüz, kamera zamanlayıcısı ve olay yönetimi |
| `Models/` | OpenCV Haar Cascade model dosyası |

OpenCV ile ilgili işlemler servis sınıflarında tutulmuştur; `Form1` bu sınıfları kullanır ve görüntüyü çizer.

## Ekran Görüntüleri

             ![Yüz algılama ve tanıma]
<img width="495" height="317" alt="örnek 1" src="https://github.com/user-attachments/assets/b04b5a57-bd13-4955-bf57-e3e9b1c5d0f7" />




## Bilinen Sınırlamalar / Geliştirme Notları

- LBPH basit ve hızlı bir yöntemdir; ışık, kamera açısı ve görüntü kalitesine duyarlıdır. En iyi sonuç eğitim ve test sırasında benzer ışıkta, aynı kamerayla alınır.
- Haar Cascade yalnızca karşıdan (frontal) bakan yüzleri algılar.
- Örnek sayısı az olduğunda benzer yüzler karışabilir; her etiket için en az 10 örnek önerilir.
- Model her açılışta kayıtlı örneklerden yeniden eğitilir, ayrı bir model dosyası saklanmaz.
- Yalnızca Windows'ta çalışır.
