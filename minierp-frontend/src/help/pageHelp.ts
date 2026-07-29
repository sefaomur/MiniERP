/** Sayfa başlığındaki yardım simgesine tıklandığında açılan kullanım bilgileri. */

export type PageHelp = {
  summary: string;
  steps: string[];
  notes?: string[];
};

export const pageHelp: Record<string, PageHelp> = {
  '/': {
    summary: 'Firmanızın stok, cari ve finans göstergeleri tek ekranda toplanır.',
    steps: [
      'Üstteki kartlar ana ürün sayısı, stok maliyet değeri, müşteri ve tedarikçi sayısını gösterir.',
      'Alacak ve borç kartları yalnızca açık (tahsil veya ödeme bekleyen) faturaların kalan tutarını toplar.',
      'Alttaki grafik son 7 gündeki satış çıkışlarının günlük toplamıdır.',
    ],
    notes: [
      'Stok maliyet değeri hareketli ortalama maliyetle hesaplanır; “liste” satırı aynı stoğun satış fiyatıyla potansiyel hasılatıdır.',
      'Sayfa her açıldığında değerler sunucudan yeniden okunur.',
    ],
  },

  '/products': {
    summary: 'Ürün kartlarını, varyantları, reçeteleri ve parti takibini buradan yönetirsiniz.',
    steps: [
      '“Yeni Ürün Ekle” ile ana ürünü oluşturun; SKU boş bırakılırsa otomatik üretilir.',
      'Varyant eklemek için formun en üstündeki seçimden ilgili ana ürünü işaretleyin.',
      'Varyantlı satırdaki oka tıklayarak alt varyantları, fiyatlarını ve stoklarını görün.',
      'Yarı mamül ve mamüllerde reçete simgesiyle malzeme listesini tanımlayın.',
      'Parti takibi açık ürünlerde paket simgesinden parti bakiyelerini inceleyin.',
    ],
    notes: [
      'Stok bu ekrandan elle değiştirilmez; giriş ve çıkışlar belgeler ile Depo Onayı üzerinden oluşur.',
      'Mevcut stok kritik seviyenin altına düştüğünde kırmızı gösterilir.',
      'Ürün ekleme, düzenleme ve silme yalnızca Yönetici rolünde açıktır.',
    ],
  },

  '/customers': {
    summary: 'Müşteri ve tedarikçi kartları ile müşteriye özel satış fiyatlarını yönetirsiniz.',
    steps: [
      '“Yeni Cari Ekle” ile kartı oluşturun ve türünü (müşteri veya tedarikçi) seçin.',
      'Etiket simgesinden ürün bazlı özel fiyat tanımlayın.',
      'Satış belgesi veya siparişinde bu cari seçildiğinde özel fiyat otomatik gelir.',
    ],
    notes: [
      'Cari türü, belgelerde hangi listede görüneceğini belirler.',
      'Hareketi olan cari silinemez.',
    ],
  },

  '/purchases': {
    summary: 'Tedarikçiden gelen fatura veya irsaliyeyi çok kalemli olarak tek seferde kaydedersiniz.',
    steps: [
      'Tedarikçiyi ve belge türünü (fatura veya irsaliye) seçin.',
      'Ürün, miktar, birim fiyat ve vergiyi girip kalemi sepete ekleyin.',
      'Belgeyi kaydettiğinizde Depo Onayı’na düşer.',
      'Alt bölümdeki geçmişten kesilmiş tüm alış belgelerini izleyin.',
    ],
    notes: [
      'Fiziksel stok girişi ancak Depo Onayı’nda gerçekleşir.',
      'Alış birim fiyatı ürünün hareketli ortalama maliyetini güncelleyecektir.',
    ],
  },

  '/purchase-orders': {
    summary: 'Tedarikçi siparişlerini oluşturur, onaylar ve mal kabulle irsaliyeye dönüştürürsünüz.',
    steps: [
      '“Yeni Sipariş” ile tedarikçi, depo ve kalemleri girin; sipariş taslak olarak açılır.',
      '“Onayla” ile siparişi kesinleştirin. Taslak sipariş düzenlenebilir ve silinebilir.',
      '“Mal kabul” ile gelen miktarları bildirin; kısmi kabul desteklenir, kalan miktar açık kalır.',
      'Oluşan mal kabul irsaliyesi Depo Onayı’nda stok girişine dönüşür.',
    ],
    notes: [
      'Siparişi iptal ettiğinizde bekleyen miktarlar kapanır.',
      'Belge numaraları sipariş için ASP, mal kabul için AIR önekiyle üretilir.',
    ],
  },

  '/sales': {
    summary: 'Müşteriye çok kalemli satış faturası veya irsaliyesi kesersiniz.',
    steps: [
      'Müşteriyi ve belge türünü seçin.',
      'Ürün, miktar ve fiyatı girip kalemi ekleyin; müşteriye özel fiyat varsa otomatik gelir.',
      'Kaydettiğinizde belge Depo Onayı’na düşer; stok orada çıkar.',
    ],
    notes: [
      'Stok yetersizse kayıt reddedilir.',
      'Çıkış hareketi o anki ortalama maliyetle damgalanır; satılan malın maliyeti buradan hesaplanır.',
    ],
  },

  '/orders': {
    summary: 'Satış siparişlerini oluşturur, kullanılabilir stoğa (ATP) göre onaylar ve sevk belgesine çevirirsiniz.',
    steps: [
      '“Yeni Sipariş” ile müşteri, sevk deposu ve kalemleri girin; sipariş taslak açılır.',
      '“Onayla” ile stoğu rezerve edin; kullanılabilir stok yetersizse onay reddedilir.',
      '“Sevk oluştur” ile irsaliyeyi kesin; belge Depo Onayı’na düşer.',
      '“İptal” rezervasyonu serbest bırakır.',
    ],
    notes: [
      'Rezervasyon fiziksel stoğu düşürmez, yalnızca kullanılabilir miktarı azaltır.',
      'Detay ekranında satır bazlı kullanılabilirlik ve öneriler görünür.',
    ],
  },

  '/planning': {
    summary: 'Satış siparişlerindeki stok eksiklerini tarar; reçeteyi patlatarak üretim ve satın alma önerir.',
    steps: [
      '“Yenile” ile taslak ve onaylı siparişleri yeniden taratın.',
      'Öneri satırındaki kullanılabilir stok, ihtiyaç ve önerilen miktarı karşılaştırın.',
      'Üretim önerisinde emir simgesiyle taslak üretim emri, satın alma önerisinde tedarikçi seçerek taslak sipariş oluşturun.',
    ],
    notes: [
      'Reçete en fazla 5 seviye derinliğinde patlatılır.',
      'Zaman fazı ve tedarik süresi hesaba katılmaz; öneriler anlık ihtiyaca dayanır.',
    ],
  },

  '/payments': {
    summary: 'Tahsilat ve ödemeleri kaydeder, açık faturalara mahsup eder ve cari bakiyeyi izlersiniz.',
    steps: [
      '“Yeni kayıt” ile işlem yönünü (tahsilat veya ödeme), cariyi, tutarı ve yöntemi girin.',
      'Otomatik mahsupta tutar en eski açık faturadan başlanarak dağıtılır; isterseniz faturaları elle seçip tutar yazın.',
      'Fatura tamamen kapandığında durumu otomatik “Ödendi” olur.',
      '“Cari bakiyeler” sekmesinden bakiyeleri görün, ekstre simgesiyle borç/alacak dökümünü açın.',
    ],
    notes: [
      'Mahsup edilmeyen tutar cari avansı olarak bekler.',
      'Kaydı silmek mahsupları geri alır; fatura yeniden açık duruma döner.',
      'Kayıt ve silme Muhasebe ile Yönetici rolündedir.',
    ],
  },

  '/reports': {
    summary: 'Stok değerlemesini ve ürün kârlılığını hareketli ortalama maliyete göre raporlar.',
    steps: [
      '“Stok değerleme” sekmesinde ürün bazlı miktar, ortalama maliyet ve maliyet değerini inceleyin.',
      '“Kârlılık” sekmesinde tarih aralığı seçin; hasılat, satılan malın maliyeti ve brüt kâr hesaplanır.',
    ],
    notes: [
      'Maliyeti henüz oluşmamış satırlar uyarı işaretiyle gösterilir.',
      'Bu rapor Muhasebe ile Yönetici rolündedir.',
    ],
  },

  '/production-orders': {
    summary: 'Üretim emirlerini açar, operasyon adımlarını bildirir ve mamül girişini oluşturursunuz.',
    steps: [
      '“Yeni Emir” ile ürün ve miktarı girin; emir taslak olarak açılır.',
      '“Serbest bırak” ile üretimi başlatın.',
      'Detay ekranından her operasyon için tamamlanan miktarı bildirin.',
      'Son operasyon bildirildiğinde bildirilen miktar kadar mamül stoğa girer, bileşenler düşülür.',
    ],
    notes: [
      'Mamülün maliyeti tüketilen bileşenlerin maliyetinden oluşur.',
      'Taslak emir silinebilir; serbest bırakılmış emir iptal edilir.',
    ],
  },

  '/warehouse': {
    summary: 'Onay bekleyen fatura ve irsaliyeleri kontrol edip stok hareketini oluşturursunuz.',
    steps: [
      'Listeden belgeyi seçip “İncele / Onayla” ile detayı açın.',
      'Kalemleri, parti ve depo bilgisini kontrol edin.',
      'Onayladığınızda stok giriş veya çıkışı ile maliyet güncellemesi yapılır.',
    ],
    notes: [
      'Onaydan sonra geri almak gerekirse belge silinir ve hareketler ters çevrilir.',
      'Bu ekran Depo ile Yönetici rolündedir.',
    ],
  },

  '/warehouses': {
    summary: 'Stok lokasyonlarını, yani depoları tanımlarsınız.',
    steps: [
      '“Depo Ekle” ile kod ve ad girin.',
      'Bir depoyu varsayılan yapın; belgelerde ve üretimde otomatik seçilir.',
      'Kullanılmayan depoyu pasife alın.',
    ],
    notes: [
      'Ürün bakiyeleri depo bazında tutulur.',
      'Depo pasife alınsa da geçmiş hareketleri korunur.',
    ],
  },

  '/stock-transfers': {
    summary: 'Depolar arasında stok taşırsınız.',
    steps: [
      '“Yeni Transfer” ile çıkış ve giriş deposunu seçin.',
      'Ürün, miktar ve gerekiyorsa parti numarasını girin.',
      'Kaydettiğinizde çıkış ve giriş hareketleri birlikte oluşur.',
    ],
    notes: [
      'Maliyet, çıkış deposundaki ortalama maliyetle giriş deposuna taşınır.',
      'Aynı depo hem çıkış hem giriş olarak seçilemez.',
    ],
  },

  '/adjustments': {
    summary: 'Fiziksel sayım sonucuna göre stok fark girişi veya çıkışı yaparsınız.',
    steps: [
      '“Yeni Düzeltme” ile düzeltme yönünü (giriş veya çıkış), depoyu ve ürünü seçin.',
      'Sayım farkı kadar miktarı, birim fiyatı ve açıklamayı girin.',
      'Parti takipli ürünlerde girişte parti numarası zorunludur; çıkışta boş bırakılırsa son kullanma tarihine göre seçilir.',
    ],
    notes: [
      'Kayıt anında stok güncellenir; ayrı bir onay adımı yoktur.',
      'Giriş düzeltmesi ürünün ortalama maliyetini etkiler.',
    ],
  },

  '/movements': {
    summary: 'Tüm stok hareketlerinin birleşik geçmişidir: alış, satış, üretim, sayım ve transfer.',
    steps: [
      'Arama kutusuyla ürün veya cari bazında filtreleyin.',
      'Kategori ve yön etiketlerinden hareketin kaynağını okuyun.',
      'Uzun listelerde alt taraftaki sayfalama ile gezinin.',
    ],
    notes: [
      'Bu ekran salt okunurdur; kayıtlar ilgili belgelerden oluşur.',
      'Satırdaki tutar vergiler dahil kalem toplamıdır.',
    ],
  },

  '/invoices': {
    summary: 'Kesilmiş tüm belgeleri izler, irsaliyeden fatura oluşturur ve durumları yönetirsiniz.',
    steps: [
      'Belgeleri tür, durum, ödenen ve kalan tutara göre inceleyin.',
      'İrsaliye satırındaki fatura simgesiyle stok tekrar hareket etmeden fatura oluşturun.',
      'Gerekirse durumu “Ödendi” olarak işaretleyin veya belgeyi silin.',
    ],
    notes: [
      'Tahsilatı mahsup edilmiş faturanın durumu elle değiştirilemez ve belge silinemez.',
      'Belge silindiğinde bağlı stok hareketleri geri alınır.',
    ],
  },

  '/categories': {
    summary: 'Ürünleri gruplamak için kategori tanımlarsınız.',
    steps: [
      '“Yeni Kategori” ile ad ve açıklama girin.',
      'Kullanımdan kaldırmak için “Aktif” kutusunu kapatın.',
      'Ürün kartında kategori seçimi zorunludur.',
    ],
    notes: ['Ürünü olan kategori silinemez; pasife almak daha güvenlidir.'],
  },

  '/attributes': {
    summary: 'Varyant üretmek için kullanılan özellikleri (renk, beden gibi) tanımlarsınız.',
    steps: [
      '“Yeni Özellik” ile özellik adını girin.',
      'Ürün kartında varyant oluştururken bu özelliğe değer atayın.',
      'Aynı ana ürün altındaki varyantlar özellik değerleriyle ayrışır.',
    ],
    notes: ['Özellik tanımları firma genelinde ortaktır.', 'Kullanımda olan özellik silinemez.'],
  },

  '/operations': {
    summary: 'Üretim rotalarında kullanılan iş istasyonu ve işlem adımlarını tanımlarsınız.',
    steps: [
      '“Yeni Operasyon” ile adı ve varsa süre bilgisini girin.',
      'Ürün reçetesinde operasyonların sırasını belirleyin.',
      'Üretim emrinde bu adımlar sırayla bildirilir.',
    ],
    notes: ['Operasyon sırası önemlidir: stok girişi son adım bildirildiğinde yapılır.'],
  },

  '/taxes': {
    summary: 'Belge kalemlerinde kullanılacak vergi oranlarını tanımlarsınız.',
    steps: [
      '“Yeni Vergi” ile kod, ad ve oranı girin.',
      'Satış ve alış belgelerinde kalem bazında vergi seçin.',
      'Kullanımdan kaldırmak için tanımı pasife alın.',
    ],
    notes: [
      'Vergi tutarları belge toplamlarına ayrı olarak yansır.',
      'Oranı değiştirmek geçmiş belgeleri etkilemez.',
    ],
  },

  '/users': {
    summary: 'Aynı firmadaki kullanıcıları ekler ve rollerini yönetirsiniz.',
    steps: [
      '“Kullanıcı Ekle” ile ad, e-posta, şifre ve rol girin.',
      'Rolü değiştirerek kullanıcının yetkilerini güncelleyin.',
      'Ayrılan kullanıcıyı pasife alın.',
    ],
    notes: [
      'Rol hem menüleri hem sunucu tarafındaki yetkileri belirler.',
      'Bu ekran yalnızca Yönetici rolündedir.',
    ],
  },
};
