# B-Connect 3 Bölge Küresel Relay Kurulum Rehberi (İstanbul + Frankfurt + ABD)

Bu kit, B-Connect'in uzak masaüstü bağlantılarını kullanıcıya **en yakın sunucu (10–25 ms)** üzerinden geçirmek için herhangi bir Ubuntu 22.04/24.04 VPS'i **2 dakikada** otomatik SSL'li (`wss://`) bölgesel Relay düğümüne dönüştürür.

> **Önemli:** Mevcut Railway sunucunuz (`biglineconnect-production.up.railway.app`) **Merkez Dizin + CRM + Lisans + Yedek (Fallback) Relay** olarak çalışmaya devam eder. Bölgesel VPS'lerde SQL/CRM veritabanına gerek yoktur — sadece sıfır gecikmeli WebSocket köprüsü (Relay) çalıştırırlar.

---

## Önerilen Ekonomik VPS Planı (~$15–20/ay Toplam)

| Bölge | Önerilen Sağlayıcı | Özellik | Tahmini Maliyet | Hedef Ping |
|---|---|---|---|---|
| **İstanbul (TR)** | Yerli VPS (Radore/DGN/Turhost/Netinternet) | 2 vCPU, 2 GB RAM, Ubuntu 24.04 | ~\$5–7 / ay | **8–18 ms** (Türkiye) |
| **Frankfurt (EU)** | Hetzner Cloud CX22 | 2 vCPU, 4 GB RAM, 20 TB trafik | ~\$4.5 / ay | **12–25 ms** (Avrupa) |
| **ABD Doğu (US)** | Hetzner US (Ashburn) veya Vultr/DO | 2 vCPU, 2–4 GB RAM | ~\$5–6 / ay | **15–28 ms** (Amerika) |

---

## 3 Adımda Kurulum

### Adım 1 — DNS Kaydı (A Record)
Alan adınızın DNS panelinde (ör. `bigus.com.tr`) her VPS için bir `A` kaydı açın:
- `tr.bigus.com.tr` → İstanbul VPS IP adresi
- `eu.bigus.com.tr` → Frankfurt VPS IP adresi
- `us.bigus.com.tr` → ABD VPS IP adresi

### Adım 2 — VPS'e Tek Komutla Kurulum
VPS'e SSH ile bağlanın, repoyu çekin ve tek satırlık kurulum betiğini çalıştırın:

```bash
git clone <REPO_URL> bconnect-relay
cd bconnect-relay/deploy-regional-relay
sudo bash install-relay-node.sh tr.bigus.com.tr tr Istanbul
```

Bu betik:
1. Docker ve Docker Compose'u otomatik kurar.
2. UFW aktifse `80` ve `443` portlarını açar.
3. `BigLineconnect.Relay` konteynerini derler ve önüne **Caddy 2** koyarak **Let's Encrypt SSL sertifikasını otomatik alır**.
4. `https://tr.bigus.com.tr/api/relay/ping` adresini test edip `"pong"` yanıtını doğrular.

### Adım 3 — Railway'de Bölge Listesini Aktifleştirme
Railway panelinde **Variables** bölümüne girip `RELAY_NODES` değişkenini ekleyin:

```text
tr|Istanbul|tr.bigus.com.tr:443;eu|Frankfurt|eu.bigus.com.tr:443;us|US East|us.bigus.com.tr:443
```

*(Tek bir İstanbul VPS ile başlamak isterseniz sadece `tr|Istanbul|tr.bigus.com.tr:443` yazabilirsiniz — Railway otomatik olarak yedek/ikinci düğüm olarak eklenir.)*

---

## Sistem Nasıl Çalışır? (Sıfır Kesinti Garantisi)

1. **`RELAY_NODES` boşsa:** Tüm mevcut ve yeni `B-Connect.exe` sürümleri 0 ms ek yükle doğrudan Railway'e bağlanır (bugünkü davranış).
2. **`RELAY_NODES` doluysa:**
   - **Host (Müşteri PC):** Açılışta merkezden düğüm listesini alır, her bölgeye `/api/relay/ping` atar, **en düşük ms** veren sunucuya (ör. İstanbul 12 ms) bağlanır ve merkez dizine *"Ben İstanbul sunucusundayım"* kaydını bırakır.
   - **Viewer (Bayi/Uzman):** 9 haneli ID'ye bağlanmadan önce merkezden `/api/relay/locate?id=...` sorgular, müşterinin bağlı olduğu İstanbul sunucusuna doğrudan `wss://tr.bigus.com.tr` üzerinden girer.
   - **Otomatik Fallback:** Herhangi bir bölgesel VPS bakıma girerse veya ulaşılamazsa istemci saniyesinde Railway merkez sunucusuna düşer; hiçbir bağlantı kopmaz.
