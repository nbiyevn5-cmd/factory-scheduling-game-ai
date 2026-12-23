# AI-Based Factory Production Scheduling Game (v4 — Proje Teslimi)

> **Esnek Atölye Çizelgeleme Problemi (FJSSP)** için dinamik iş gelişleri, makineler arası hazırlık (setup) süreleri, makine uygunluk kısıtları ve rastgele arızalar (**MTBF/MTTR**) altında çalışan, **Unity C#** tabanlı ve **tarayıcıda canlı çalıştırılabilir (`index.html`)** yapay zekâ destekli üretim çizelgeleme simülasyonu.

| Bilgi | Detay |
| :--- | :--- |
| **Ders** | BLM5026 – Bilgisayar Oyunlarında Yapay Zeka (Güz 2026) |
| **Öğrenci** | Nihad Nabiyev (`26435004016`) |
| **Öğretim Üyesi** | Doç. Dr. İzzet Fatih ŞENTÜRK |
| **Kurum** | Bursa Teknik Üniversitesi — Bilgisayar Mühendisliği |
| **Kaynak Kod & Demo** | Unity C# (`Scripts/`) + Canlı Tarayıcı Demosu (`index.html`) |
| **Repository** | `nbiyevn5-cmd/factory-scheduling-game-ai` |

---

## 🎥 Sunum ve Demo Videoları

Proje anlatımı, kaynak kodların detaylı incelemesi ve canlı simülasyon gösterimi iki bölüm hâlinde YouTube'a yüklenmiştir:

* **Bölüm 1 — Proje Anlatımı ve Kod İncelemesi (~24 dk):** [YouTube'da İzle](https://youtu.be/eYr4OqQHhrU?si=UuHwC255vw0YqeJh)
  * Problem tanımı (FJSSP), fabrika darboğaz ve arıza senaryoları
  * `Models.cs`, `SchedulingPolicies.cs`, `FactorySimulationManager.cs` ve `FactoryUIManager.cs` dosyalarının satır satır mimari ve mantık incelemesi
  * Action Masking, klasik baseline kuralları (`FIFO`, `EDD`, `SPT`) ve `PPO` ablation varyantlarının karşılaştırması
* **Bölüm 2 — Canlı Simülasyon Demosu (`index.html`):** [YouTube'da İzle](https://youtu.be/QELcQmBfpoQ?si=_6lsA8frpO3otwB1)
  * 5 makineli üretim hattının gerçek zamanlı çalışması
  * Makine durum geçişleri (`Idle`, `Processing`, `Setup`, `Breakdown`), anlık KPI takibi ve Gantt çizelgesi

---

## 📌 Proje Özeti ve Mimari

Gerçek üretim hatlarında gelen işler sürekli değişir; farklı iş tipleri (`A`, `B`, `C`, `D`) arasında geçiş yapılırken **kurulum/hazırlık (setup) süresi** oluşur ve makineler beklenmedik şekilde **arızalanabilir**. Bu proje, bu dinamik ortamda hangi işin hangi uygun makineye ve hangi sırayla atanacağına anlık karar veren bir **AI destekli sevk (dispatching) sistemi** sunar.

Sistem iki ana katmandan oluşur:
1. **Unity C# Simülasyon Çekirdeği (`Scripts/`):** Nesne yönelimli veri modelleri, `Action Masking` güvenlik filtresi, karar politikaları (`FIFO`, `EDD`, `SPT`, `PPO`, ablation varyantları), stokastik arıza/iş üretim motoru ve UI bağlayıcısı.
2. **Etkileşimli Web Görselleştirmesi (`index.html`):** C# çekirdek mantığının birebir tarayıcıya aktarılmış, kurulum gerektirmeyen canlı simülasyon ve Gantt çizelgesi arayüzü.

---

## 🧠 Uygulanan Karar Politikaları ve Ablation Çalışması

### 1. Action Masking (Güvenlik / Geçerlilik Filtresi)
Her karar adımında `SchedulingPolicies.GetValidMachinesForJob(...)` metodu devreye girer ve yalnızca:
* Durumu **`Idle`** (boşta ve arızasız) olan,
* İlgili işin **`EligibleMachines`** (uygun makine) listesinde yer alan

makineleri seçilebilir kılar. Böylece arızalı, meşgul veya uygunsuz makineye geçersiz atama yapılması kod seviyesinde engellenir.

### 2. Klasik Baseline Politikaları
| Politika | Seçim Kuralı (İş) | Makine Seçim Kriteri |
| :--- | :--- | :--- |
| **`FIFO`** *(First-In-First-Out)* | En erken geliş zamanına (`ArrivalTime`) sahip iş | En az toplam meşguliyete (`TotalBusyTime`) sahip uygun makine |
| **`EDD`** *(Earliest Due Date)* | Teslim tarihi (`DueDate`) en yakın iş (eşitlikte erken gelen) | En düşük hazırlık süresi (`getSetupTime`) gerektiren uygun makine |
| **`SPT`** *(Shortest Processing Time)* | En kısa işlem süresine (`ProcessingTime`) sahip iş | İşlem süresini en hızlı bitiren (`ProcessingTime / SpeedFactor`) uygun makine |

### 3. Önerilen Yöntem: `PPO` Skor Politikası ve Ablation
`SelectPPOAction(...)` fonksiyonu, her geçerli `(iş, makine)` çifti için aşağıdaki bileşik skoru hesaplar ve en yüksek skorlu eşleşmeyi seçer:

$$\text{Score} = (w_{\text{urgency}} \cdot \text{urgency}) + (0.85 \cdot \text{Priority}) + (1.30 \cdot \text{loadBalance}) - (w_{\text{setup}} \cdot \text{setup}) - (0.22 \cdot \text{proc})$$

* `urgency = 1 / max(1, DueDate - currentTime)` (sıfıra bölünme korumalı gecikme/aciliyet terimi)
* `loadBalance = 1 / (1 + TotalBusyTime * 0.04)` (makineler arası yük dengeleme terimi)
* `proc = ProcessingTime / SpeedFactor` (makine hızına göre normalize edilmiş işlem süresi)
* `setup = getSetupTime(LastJobType, JobType)` (iş tipi değişiminde `3.5s`, aynı tipte `0s`)

**Ablation Varyantları:**
| Varyant | `wUrgency` | `wSetup` | Amaç |
| :--- | :---: | :---: | :--- |
| **`PPO`** *(Tam Model)* | `3.20` | `0.45` | Aciliyet, öncelik, yük dengesi, setup ve işlem süresini birlikte optimize eder |
| **`PPO_NoSetup`** | `3.20` | `0.00` | Setup (hazırlık) süresi cezasının performansa etkisini ölçer |
| **`PPO_NoTardiness`** | `0.00` | `0.45` | Gecikme/aciliyet teriminin zamanında teslim oranına etkisini ölçer |

---

## ⚙️ Simülasyon Senaryoları ve Makine Durumları

### Yük ve Arıza Senaryoları (`LoadScenario`)
| Senaryo | İş Sayısı | Geliş Aralığı | MTBF / MTTR Profili |
| :--- | :---: | :---: | :--- |
| **`LowLoad`** | 50 | `1.7s` | Standart (`baseMTBF = 120s`, `MTTR = 12s`) |
| **`MediumLoad`** | 75 | `1.7s` | Standart (`baseMTBF = 120s`, `MTTR = 12s`) |
| **`HighLoad`** | 110 | `1.1s` | Sık iş gelişi, dar tolerans (`slack = 14s`) |
| **`HighBreakdown`** | 60 | `1.7s` | Yüksek arıza sıklığı (`baseMTBF = 55s`, `MTTR = 18s`) |

### Makine Durum Renk Kodları (`MachineState`)
* 🟢 **`Idle` (Yeşil):** Boşta ve yeni iş almaya hazır.
* 🔵 **`Processing` (Mavi):** Aktif olarak bir işi işliyor.
* 🟠 **`Setup` (Turuncu):** Farklı iş tipine geçiş için kurulum/hazırlık yapıyor.
* 🔴 **`Breakdown` (Kırmızı):** Arızalı (MTTR süresi dolana kadar devre dışı; `Action Masking` ile korumada).

---

## 📊 Takip Edilen KPI Metrikleri (`KPISnapshot`)

`FactorySimulationManager.GetSnapshot()` metodu simülasyon boyunca aşağıdaki performans göstergelerini anlık olarak hesaplar:
* **`CompletedJobs / TotalJobs`:** Tamamlanan ve toplam üretilen iş sayısı
* **`Makespan`:** Tüm tamamlanan işlerin bitiş zamanı (maksimum tamamlanma süresi)
* **`TotalTardiness` & `AverageTardiness`:** Toplam ve iş başına ortalama gecikme süresi (`max(0, CompletionTime - DueDate)`)
* **`OnTimeDeliveryRate (%)`:** Gecikmesiz teslim edilen işlerin yüzdesi (`Tardiness <= 0.01s`)
* **`MachineUtilization (%)`:** Makinelerin toplam kapasite içindeki verimli çalışma oranı
* **`TotalSetupTime` & `TotalIdleTime`:** Toplam hazırlık ve boşta bekleme süreleri
* **`BreakdownCount`:** Simülasyon boyunca gerçekleşen toplam arıza sayısı

---

## 📂 Proje Dosya Yapısı

```text
factory-scheduling-game-ai/
├── Scripts/
│   ├── Models.cs                    # Job, Machine, GanttEntry, KPISnapshot veri modelleri ve enum'lar
│   ├── SchedulingPolicies.cs        # Action Masking, FIFO, EDD, SPT, PPO ve Ablation karar politikaları
│   ├── FactorySimulationManager.cs  # Simülasyon döngüsü, iş üretimi, MTBF/MTTR arızaları ve KPI hesabı
│   └── FactoryUIManager.cs          # Makine durum renkleri, seçili makine bilgisi ve canlı KPI paneli
├── index.html                       # Kurulum gerektirmeyen canlı tarayıcı simülasyon demosu (v4)
└── README.md                        # Proje dokümantasyonu, mimari özet ve demo video bağlantıları
