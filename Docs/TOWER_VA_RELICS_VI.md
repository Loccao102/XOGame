# Cẩm Nang Toàn Diện: Tháp Thử Thách (Tower 1.0 & Tower 2.0) và Bách Khoa 40 Relics

> Tài liệu tham chiếu chuẩn kỹ thuật & chiến thuật cho **Caro X-O Pro**, tổng hợp 100% trực tiếp từ mã nguồn (`XORoguelikeCatalog.cs`, `XORelicArchetypes.cs`, `XORoguelikeRunState.cs`, `XOCaroEngine.cs`, `XOCaroSkillsAndRelics.cs`, `XOBossOmens.cs`, `XOTower2Combat.cs`, `XOTower2AI.cs`).

---

## Mục Lục

1. [Phần 1: Tổng Quan & So Sánh Chi Tiết Tower 1.0 vs Tower 2.0](#phần-1-tổng-quan--so-sánh-chi-tiết-tower-10-vs-tower-20)
2. [Phần 2: Các Cơ Chế Cốt Lõi Của Tháp](#phần-2-các-cơ-chế-cốt-lõi-của-tháp)
3. [Phần 3: Hướng Dẫn Chi Tiết Toàn Bộ 10 Tầng (F1 → F10)](#phần-3-hướng-dẫn-chi-tiết-toàn-bộ-10-tầng-f1--f10)
4. [Phần 4: Bách Khoa Toàn Thư 40 Relics](#phần-4-bách-khoa-toàn-thư-40-relics)
   - [4.1. Thống Kê Phân Bổ Theo Hệ & Độ Hiếm](#41-thống-kê-phân-bổ-theo-hệ--độ-hiếm)
   - [4.2. Hệ Attack (Tấn Công — 15 Relics)](#42-hệ-attack-tấn-công--15-relics)
   - [4.3. Hệ Defence (Phòng Thủ — 9 Relics)](#43-hệ-defence-phòng-thủ--9-relics)
   - [4.4. Hệ Economy (Kinh Tế — 9 Relics)](#44-hệ-economy-kinh-tế--9-relics)
   - [4.5. Hệ Terrain (Địa Hình — 7 Relics)](#45-hệ-terrain-địa-hình--7-relics)
   - [4.6. Tiêu Điểm 4 Shape Relics Độc Quyền Tower 2.0 (Kèm Sơ Đồ Lưới 3×3)](#46-tiêu-điểm-4-shape-relics-độc-quyền-tower-20-kèm-sơ-đồ-lưới-3x3)
5. [Phần 5: 5 Giáo Án Build Relic Mạnh Nhất (Meta Builds)](#phần-5-5-giáo-án-build-relic-mạnh-nhất-meta-builds)

---

## Phần 1: Tổng Quan & So Sánh Chi Tiết Tower 1.0 vs Tower 2.0

**Tower of Champions** là chế độ Roguelike leo 10 tầng trên bàn cờ **15×15** với 10 Boss Blinds biến dị, Seed ngẫu nhiên (`#10000`–`#99999`), Điềm Báo (Boss Omens), Trang Bị Boss (Boss Gear), và Cửa Hàng Relic (Caravan Shop) giữa các tầng. Game cung cấp **2 chế độ Tháp độc lập**:

- **Tower 1.0 (`GameMode.TowerClimb`)**: Trải nghiệm Roguelike Caro cổ điển, 1 Tim "Sudden Death" — nối 5 (hoặc 2×5 ở F8/F10) để kết liễu ngay lập tức.
- **Tower 2.0 (`GameMode.Tower2`)**: Chiến đấu theo thanh **Boss HP & Player 100 HP + Khiên (Shield)** kết hợp cơ chế **Shape-Capture (ghép hình `+`, `×`, `2×2`, `◇`)**, xóa hàng Finisher để đánh nhiều hiệp trên cùng một bàn cờ, cùng hệ số nhân sát thương cộng dồn kiểu Balatro.

### Bảng So Sánh 12 Tiêu Chí: Tower 1.0 vs Tower 2.0

| # | Tiêu Chí | Tower 1.0 (`TowerClimb`) | Tower 2.0 (`Tower2`) |
|---|---|---|---|
| **1** | **Điều kiện thắng tầng** | Nối đủ 5 quân X liên tiếp (F8 sau lượt 10 & F10 cần **2 đường 5 tách biệt**; `BloodPact` giảm xuống 4; `DiagonalPrism` thắng ngay bằng đường chéo 4 mở 2 đầu). | Đưa **Boss HP về 0** (từ 120 HP ở F1 đến **560 HP** ở F10) bằng Caro Finisher, Shape Combos, Fork/Four/Open-3 và phá Boss Core. |
| **2** | **Điều kiện thua tầng / kết thúc Run** | Boss nối đủ 5 (hoặc 2×5), hết nước đi (**Hands**) mà không còn `SecondWind`, hoặc hòa đầy bàn → Mất 1 Tim (`Lives: 1 → 0`), Run kết thúc (trừ khi có `CrimsonWard`). | **Player HP về 0** (sau khi đã trừ Shield, cứu sinh Relic & Last Stand) hoặc hết **Hands** → Run kết thúc và reset về F1. |
| **3** | **Sinh lực (Tim vs HP & Shield)** | **1 Tim duy nhất** (`MaxLives = 1`, Sudden Death). Không dùng thanh HP hay Shield. | **100 HP tối đa** (`PlayerMaxHp = 100`, mang xuyên suốt 10 tầng) + **Shield tối đa 120** (tạo từ `BulwarkIdol`, `Defence 3/3`, `BastionSquare`, `Parry Counter`). |
| **4** | **Cơ chế Finisher xóa hàng** | Không xóa hàng — nối đủ điều kiện là kết thúc trận ngay lập tức (trừ F8/F10 khóa đường 5 thứ nhất để đánh tiếp đường 5 thứ hai). | **Có xóa hàng!** Khi X hoặc O nối 5 (hoặc 4 với `BloodPact`), hàng quân đó **phát nổ, gây sát thương lớn rồi biến mất** khỏi bàn cờ để trận chiến tiếp diễn mượt mà. |
| **5** | **Last Stand (Sống sót 1 HP)** | Không có (thay bằng cứu sinh từ Relic `VampireFang` / `RedTalisman` / `CrimsonWard`). | **Có!** Mỗi trận 1 lần: nếu đòn Boss Finisher hạ Player từ `> 1 HP` xuống `0 HP` (sau khi đã xét `CrimsonWard` & `VampireFang`), người chơi tự động giữ lại **1 HP** (`LAST STAND!`). |
| **6** | **Xếp hạng S / A / B sau tầng** | Không có xếp hạng S/A/B (thưởng cố định theo tầng + Relic/Omen). | **Có!**<br>• **Rank S**: Không mất HP (`hpLost == 0`) và thắng trong `≤ 65%` giới hạn Hands → thưởng thêm `max(15, coinReward / 2)` Xu + **+1 Free Reroll**.<br>• **Rank A**: Kết trận với `PlayerHp ≥ 50` → thưởng thêm `max(8, coinReward / 5)` Xu.<br>• **Rank B**: Các trường hợp còn lại. |
| **7** | **Campfire Heal & Free Reroll trong Shop** | **Không có.** Nút Campfire Heal ẩn hoàn toàn; Reroll dùng Quảng cáo thưởng (`Reroll (Ad)`). | **Có Campfire Heal**: hồi **+35 HP** với giá **30 Xu** trong Caravan Shop. Dùng **Free Reroll** kiếm được từ Rank S để đổi hàng miễn phí. |
| **8** | **Hệ thống AI của Boss** | `XOHeuristicAI` (F1–F5) và `XOBossAI` tìm kiếm VCF + 2-ply theo ELO (F6–F10). | Nâng cấp thêm tầng **`XOTower2AI`**: ưu tiên Finisher ngay, bật chế độ tấn công quyết liệt khi Boss `≤ 35% HP` hoặc X sắp tử vong, bảo vệ Boss Core khi X vây `≥ 2` cạnh, và đọc/chặn đòn Shape 1-nước (độ chính xác 35%–100% theo tầng/ELO). |
| **9** | **Pool Relic & Relic khởi đầu** | Pool **36 Relics** (loại bỏ hoàn toàn 4 Shape Relics của T2 để tránh ra đồ vô dụng). Bắt đầu Run với **0 Relic**. | Pool đầy đủ **40 Relics** (36 chung + 4 Shape Relics). Bắt đầu mọi Run mới với **`Cross Sigil (+)` trang bị sẵn** và đảm bảo ít nhất 1 Shape Relic chưa sở hữu trong mỗi lần Draft nhỏ (`≤ 5` món). |
| **10** | **Gợi ý hoàn thành Shape trên bàn cờ** | Không áp dụng. | `GetShapeCompletionHints` tự động hiện vòng sáng vàng cam (`ShapeHintRing`) trên ô trống hoàn thành `+`, `×`, `2×2`, `◇` ở lượt X, kèm sơ đồ mini 3×3 trong popup chi tiết Relic. |
| **11** | **Hệ số nhân sát thương (Balatro +Mult)** | Không áp dụng (trận đấu phân định bằng thế cờ trực tiếp). | Sát thương thực = `Round(BaseDmg × (1.0 + Clamp(bonusMult, 0, 2.5)))`, tối đa **×3.5**. Tích cộng dồn từ `WarDrum`, `GlassCannon`, `BloodPact`, `DiagonalPrism`, `OverclockCoil`. |
| **12** | **Lưu trữ Save (Storage Isolation)** | Lưu riêng với tiền tố **`XO_Rogue_`** (`DefaultRun`). Hoàn toàn không dính dữ liệu Tower 2.0. | Lưu riêng với tiền tố **`XO_Tower2_`** (`Tower2Run`). Có thể leo song song cả hai tháp độc lập. |

---

## Phần 2: Các Cơ Chế Cốt Lõi Của Tháp

### 2.1. Giới Hạn Nước Đi (Hands) & Công Thức Tính Thực Tế

Mỗi tầng có một số nước đi tối đa (**Hands**) dành cho quân X của người chơi (`PlayerMovesThisMatch`). Nếu `maxPlayerMoves == 0` trong dữ liệu tầng, trò chơi áp dụng mức mặc định **`DefaultMoveLimit = 45`** nước.

**Công thức chính xác từ `XORoguelikeRunState.GetMoveLimit` & `ComputeMoveLimit`:**

```text
BaseHands     = (blind.maxPlayerMoves > 0) ? blind.maxPlayerMoves : 45
                (Nếu có Omen ShortHands: BaseHands = Max(16, BaseHands - 6))
Sau Hourglass = BaseHands + (có Sand Hourglass ? 6 : 0)
Sau GlassC.   = có Glass Cannon ? Max(12, Sau Hourglass - 8) : Sau Hourglass

BonusHands    = BonusHandsThisMatch             (+10 khi kích hoạt Second Wind)
              + (MirrorPrism cạnh Hourglass ? 6 : 0)
              + GoldenInterestHands             (Economy 3/3: +1 mỗi 200 Xu hiện có, tối đa +4)
              + AttackSetBonus                  (Attack 3/3: +4)
              + (có War Drum ? 2 × số Attack Relic : 0)
              + (có Ember Brand ? Clamp(EmberGrowth, 0, 8) : 0)

Tổng Hands    = Sau GlassCannon + BonusHands
```

> **Lưu ý quan trọng:**
> - Nếu Floor 5 (`TheArm`) vô hiệu hóa một Relic cộng Hands (ví dụ `Hourglass` hay `WarDrum`), hiệu ứng của Relic đó bị tắt trong tầng 5.
> - Khi hết Hands mà trận vẫn đang diễn ra, nếu trang bị **`Second Wind`** thì Relic tự hủy và cộng ngay **+10 Hands**; nếu không sẽ thua tầng ngay lập tức.

### 2.2. 6 Trang Bị Của Boss (`BotEquipmentType`)

Boss dùng trang bị theo nhịp `XOBossKit.CanUseSkill`: **lần đầu kích hoạt miễn phí** (miễn đạt ngưỡng đe dọa), các lần sau phải chờ đủ `bossSkillCooldown × 2` nước đi tổng (plies) kể từ lần trước.

| Trang Bị Boss | Tầng Xuất Hiện | Điều Kiện & Hiệu Ứng | Cách Khắc Chế Tốt Nhất |
|---|---|---|---|
| **`FrostStaff`** (Trượng Băng) | F3, F9 | Khi X tạo thế đe dọa `EvaluatePoint ≥ 12.000` (từ Open-3 trở lên) và Boss chưa thắng ngay: dự báo trước 1 lượt (`FreezeCell`), sau đó đóng băng ô đó trong **2 lượt tick** (sau nước đi của Boss nên khi tan băng X đi trước). | 1) **Đặt X thẳng vào ô dự báo** để phản đòn (`INTENT COUNTERED!`).<br>2) Đeo **`ThawCharm`**: băng đảo ngược chỉ khóa Boss, X vẫn đánh bình thường! |
| **`FlameBlade`** (Kiếm Lửa) | F5, F8 | Khi một quân X đã đặt có điểm đe dọa `≥ 6.000`: dự báo trước 1 lượt (`FlameBomb`), sang lượt Boss sẽ **thiêu hủy quân X đó** trước khi Boss đi. | Tạo thế thắng ngay trong lượt của bạn trước khi bom nổ, hoặc dùng thế **Fork (2 đường công)** để dù mất 1 quân vẫn thắng bằng đường còn lại. |
| **`ThornArmor`** (Giáp Gai) | F6 | Khi một ô trống có điểm đe dọa của X `≥ 8.000`: dự báo trước 1 lượt (`ThornRock`), sang lượt Boss sẽ **biến ô đó thành Đá Cản (`RockObstacle`) vĩnh viễn**. | Chiếm ô bị đánh dấu ngay trong lượt mình (nếu rơi được tới đúng hàng ở Gravity Drop), hoặc đeo **`SiegeRam`** để đập tan Đá Cản và đặt quân X lên đó! |
| **`MirrorAegis`** (Khiên Gương) | F4 | **Nội tại vĩnh viễn:** Boss hoàn toàn **miễn nhiễm** với kỹ năng chiến thuật **`Bomb`** và **`Swap`** của người chơi. | Không tốn Bomb/Swap vào Boss; dùng **`Freeze`** (vẫn có tác dụng), **`ShatterHammer`**, **`DominoGauntlet`**, hoặc phá **Boss Core**! |
| **`ThunderHammer`** (Búa Sấm) | F7 | Cứ mỗi **`doubleMoveEvery = 8` plies** (hoặc `6` nếu có Omen `Hasty`), Boss thực hiện **Double Move (đi 2 nước liên tiếp)**! | Canh đúng nhịp ply 8, 16, 24 để không để hở Open-3 của Boss; đeo **`GuardianAegis`** / **`Counterstrike`**; ưu tiên phá **Boss Core** ở F7! |
| **`OmniCrown`** (Vương Miện Tối Thượng) | F10 | **Tổng hợp tối thượng:**<br>1) Miễn nhiễm `Bomb` & `Swap` (như `MirrorAegis`).<br>2) **Double Move** mỗi 8 plies (6 nếu `Hasty`).<br>3) Xoay vòng dự báo 3 chiêu: `FreezeCell` → `FlameBomb` → `ThornRock` (2 lần/trận, hồi 8 nước Boss). | Đeo **`CrownOfOmni`** (-400 ELO Boss), **`ThawCharm`**, **`Phoenix Sigil` / `Red Talisman`** và **phá Boss Core sớm** để làm câm lặng toàn bộ trang bị trong 4 plies! |

### 2.3. Boss Intent (Dự Báo Chiêu) & Mid-Match Shifts (Biến Chuyển Giữa Trận)

- **Boss Intent (Dự báo trước 1 lượt):** Các chiêu chủ động của `FrostStaff` (`FreezeCell`), `FlameBlade` (`FlameBomb`), `ThornArmor` (`ThornRock`) và `OmniCrown` đều **đánh dấu ô mục tiêu trước 1 lượt** trên bàn cờ kèm cảnh báo của Boss.
  - Với `FreezeCell` và `ThornRock`: nếu người chơi **chiếm ô mục tiêu trước khi chiêu nổ**, chiêu bị hóa giải hoàn toàn (`INTENT COUNTERED!`) và vẫn tính là Boss đã tiêu tốn 1 lần dùng kỹ năng!
  - Với `FlameBomb`: chiêu nhắm vào 1 quân X đã có sẵn trên bàn — hãy tận dụng 1 lượt đệm để kết liễu trận hoặc dựng thêm tuyến công phụ.
- **Mid-Match Shifts (Biến chuyển giữa trận):** Xảy ra 1 lần duy nhất khi tổng số nước đi (`MoveHistory.Count`) đạt mốc quy định:
  - **Floor 5 (Ply 10):** Kích hoạt **Gomoku Seal (`StrictCaro`)** — hàng 5 bị chặn cả 2 đầu bởi O sẽ **không thắng**.
  - **Floor 8 (Ply 10):** Kích hoạt **Twin Dragon (`RequiredWinLines = 2`)** — trong Tower 1.0, cả 2 bên phải hoàn thành **2 đường 5 tách biệt** mới thắng (nếu bạn thắng trước ply 10 thì chỉ cần 1 đường 5!).
  - **Floor 9 (Ply 12):** Kích hoạt **Blizzard** — đóng băng ngẫu nhiên **3 ô chiến thuật** trong 2 lượt tick.
  - **Floor 10 (Sụp đổ liên hoàn — `hasCollapsingPerimeter`):** Vòng viền ngoài cùng của bàn cờ 15×15 sụp thành Đá Cản (`RockObstacle`), thu hẹp dần 15×15 → 13×13 → 11×11... tại các mốc **`MoveHistory.Count == 10, 18, 20, 30, 40...`** (tối đa 5 vòng).

### 2.4. Boss Core (Lõi Boss — Caro × Cờ Vây) Trên F4, F7, F9, F10

Trên 4 tầng Boss chủ chốt (**F4, F7, F9, F10**), ngay đầu trận xuất hiện 1 quân O đặc biệt phát sáng vòng tím ở khu vực trung tâm (bán kính 1–3 ô quanh tâm): **Boss Core**.
- **Bảo hộ đặc biệt:** Boss Core **không thể** bị phá bởi `Bomb`, `Swap`, `ShatterHammer`, `DominoGauntlet`, `Fury Chain`, `XBladeCrest`, `EncircleRing` hay hiệu ứng xóa hàng Finisher.
- **Cách phá hủy:** Đặt quân X **bao vây ít nhất 3 trên 4 cạnh trực giao** (Trên, Dưới, Trái, Phải) của ô Boss Core!
- **Phần thưởng phá Lõi:**
  - **Trong cả Tower 1.0 & Tower 2.0:**
    - Quân Boss Core nổ tung & bị xóa khỏi bàn cờ.
    - **Choáng Boss 1 lượt (`BossStunnedTurns = 1`)** + **Tặng ngay +1 lượt đi thêm cho X**!
    - **Câm lặng trang bị Boss trong 4 plies (`BossEquipmentSilencedPlies = 4`)** và xóa sạch Boss Intent đang chờ nổ!
    - Thưởng ngay **+35 Xu**.
  - **Thưởng thêm độc quyền Tower 2.0:** Gây ngay **120 Base DMG (Crit)** lên Boss HP (có nhân với toàn bộ hệ số `+Mult` và kích hoạt hút máu `VampireFang`!).
  - *Cảnh báo Tower 2.0:* AI `XOTower2AI` biết phòng thủ Boss Core — ngay khi bạn vây được **2 cạnh trực giao**, Boss sẽ ưu tiên đặt O vào 1 cạnh trống để cứu Lõi!

### 2.5. Boss Omens (Điềm Báo Ngẫu Nhiên Theo Seed)

Mỗi tầng từ F3 trở lên có xác suất mang 1 **Boss Omen** cố định theo `RunSeed`:
- **Tầng 1–2:** `0%` (không có Omen)
- **Tầng 3–5:** `35%`
- **Tầng 6–8:** `55%`
- **Tầng 9–10:** `80%`

| Boss Omen | Tầng Có Thể Xuất Hiện | Hiệu Ứng Chi Tiết |
|---|---|---|
| **`Elite`** | F3–F10 | Boss mạnh thêm **+200 ELO**, thưởng Xu tầng tăng **+50%** (`×1.5`). |
| **`Relentless`** | Tầng có Boss Gear chủ động (`FrostStaff`, `FlameBlade`, `ThornArmor`, `ThunderHammer`, `OmniCrown` — loại trừ `None` & `MirrorAegis`) | Trang bị Boss có thêm **+1 lần kích hoạt/trận** và giảm hồi chiêu đi **2 nước Boss** (tối thiểu 0). |
| **`Hasty`** | Chỉ tầng có `ThunderHammer` (F7) hoặc `OmniCrown` (F10) | Chu kỳ Double Move của Boss rút ngắn **2 plies** (từ 8 xuống **6 plies**, tối thiểu 4). |
| **`ShortHands`** | F3–F10 | Giới hạn Hands cơ bản bị giảm **-6 nước** (tối thiểu 16 nước trước khi cộng Relic). |
| **`Wealthy`** | F3–F10 | Boss mạnh thêm **+100 ELO**, thưởng Xu tầng tăng **×2 (+100%)**. |

### 2.6. Combo Vị Trí Slot (`MirrorPrism` & `OverclockCoil`)

Trong **Caravan Shop**, người chơi có **4 ô Relic (`Slot #1` → `Slot #4`)** và có thể **kéo-thả để sắp xếp lại thứ tự** bất kỳ lúc nào:

1. **`Mirror Prism` (Lăng Kính Phản Chiếu — Economy, Rare, 55c):**
   - Sao chép và **nhân đôi hiệu ứng hoặc số lần kích hoạt (+1 charge)** của Relic nằm **ngay sát bên phải nó** (`Slot[i]` là `MirrorPrism` → buff `Slot[i+1]`).
   - *Các tương tác tăng chỉ số đặc biệt khi đặt bên phải `MirrorPrism`:*
     - Các Relic có Charge (`TwinThreat`, `Counterstrike`, `OpeningGambit`, `ShatterHammer`, `GuardianAegis`, `SiegeRam`, `DominoGauntlet`, `PhantomBridge`): tăng **+1 lần dùng/trận** (ví dụ `OpeningGambit` kích hoạt ở cả quân X thứ 3 **và** quân X thứ 6!).
     - `Hourglass`: **+6 Hands bổ sung** (tổng +12 Hands!).
     - `ChronoPocket`: **4 Undo miễn phí/tầng** thay vì 2.
     - `GlassCannon`: Chu kỳ thưởng thêm lượt giảm một nửa (từ mỗi **12** quân xuống mỗi **6** quân!).
     - `AlchemistStone` & `KnightStep`: Thưởng Xu tăng gấp đôi (**+20c** thay vì +10c); trong T2, `KnightStep` tăng sát thương cộng thêm từ **+25 → +40 Base DMG**.
     - **4 Shape Relics (Tower 2.0):** `CrossSigil` **90 → 140 DMG**; `XBladeCrest` **110 → 165 DMG**; `BastionSquare` **35 → 55 DMG & +25 → +40 Shield**; `EncircleRing` **85 → 130 DMG & +12 → +20 HP**!
   - *Lưu ý:* `MirrorPrism` không thể buff chính nó hoặc `OverclockCoil`.
2. **`Overclock Coil` (Cuộn Ép Xung — Attack, Legendary, 65c):**
   - Relic đặt ở **Slot #1** nhận thêm **+1 lần kích hoạt/trận** (tối đa **3 lần/trận** nếu Slot #1 không phải MirrorPrism? — chính xác: đặt Relic mạnh ở Slot #1 để nhận +1 từ `OverclockCoil`; còn nếu muốn **+2 charges (tổng 3 lần/trận)** thì không cộng dồn cùng Slot #1 với `MirrorPrism` vì Slot #1 không có ô bên trái! Do đó công thức chuẩn là: **Slot #1 = Relic kích hoạt chính (nhận buff OverclockCoil +1 charge & +0.35 Mult ở T2), Slot #2 = `MirrorPrism`, Slot #3 = Relic kích hoạt thứ hai (nhận buff MirrorPrism x2), Slot #4 = `OverclockCoil`**!).
   - Đồng thời nâng **giới hạn lượt cộng thêm từ Relic mỗi trận (`RelicExtraTurnCap`) từ `2` lên `3`**!
   - *Trong Tower 2.0:* Bất kỳ khi nào Relic ở **Slot #1** kích hoạt đòn tấn công/Shape, đòn đó nhận thêm **`+0.35` Mult**!

### 2.7. 4 Bộ 3/3 Set Bonuses (`XORelicArchetypes`)

Khi trang bị từ **3 Relic cùng Hệ** (trong tổng 4 ô), Bộ 3/3 tương ứng tự động kích hoạt:

| Hệ (Archetype) | Điều Kiện | Hiệu Ứng Trong Tower 1.0 | Hiệu Ứng Bổ Sung Trong Tower 2.0 |
|---|---|---|---|
| **Attack 3/3** | ≥ 3 Attack Relics | **+4 Hands** mỗi tầng + **`Fury Chain`** (1 lần/trận): khi tạo thế **Fork** (`atkScore ≥ 35.000`), tự động **phá hủy 1 quân O liền kề** (không phải Boss Core). | Đòn **Fork Crit** nhận thêm **+40 Base DMG** (80 → **120 Base DMG** trước khi nhân Mult)! |
| **Defence 3/3** | ≥ 3 Defence Relics | **Boss -100 ELO** + **`Bastion Counter`** (1 lần/trận): khi chặn thế 4 của Boss (`defScore ≥ 22.000`), tự động **đóng băng ô đe dọa mạnh nhất của Boss trong 2 lượt** (chỉ khóa Boss O!). | Bắt đầu mỗi tầng với **+15 Shield** bổ sung + đòn **Parry Counter** tăng khiên từ **+15 → +25 Shield**! |
| **Economy 3/3** | ≥ 3 Economy Relics | **+25% Xu thưởng tầng** + **`Golden Interest`**: nhận **+1 Hands cho mỗi 200 Xu đang giữ** (tối đa **+4 Hands** ở mốc ≥ 800 Xu). | Tương tự T1 (+25% Xu thưởng tầng giúp mua Campfire Heal & Relic dễ dàng + tới +4 Hands). |
| **Terrain 3/3** | ≥ 3 Terrain Relics | **+2 ô Vàng gần tâm** đầu trận + **`Living Board`**: mỗi khi người chơi ăn bất kỳ Ô Đặc Biệt nào, bàn cờ **tự sinh thêm 1 ô Vàng hoặc ô Sấm Sét mới** trong bán kính 3 ô! | Tương tự T1 — kết hợp cực mạnh với `BountyHunter` & chuỗi thêm lượt từ ô Sấm Sét. |

---

## Phần 3: Hướng Dẫn Chi Tiết Toàn Bộ 10 Tầng (F1 → F10)

### Bảng Tóm Tắt Nhanh Toàn Bộ 10 Tầng (15×15)

| Tầng | Bản Đồ & Boss | ELO | AI | Hands | Boss HP (T2) | Boss DMG (T2) | Xu | Trang Bị Boss | Boss Core | Luật / Biến Thể Đặc Biệt |
|---|---|---|---|---|---|---|---|---|---|---|
| **F1** | Verdant Plains · **Apprentice Nova** | 650 | Easy | 45 | 120 | 28 *(42 BP)* | 25c | Không | Không | Classic 15×15 Caro |
| **F2** | Jungle Minefield · **Sentinel Jax** | 800 | Easy | 45 | 150 | 30 *(45 BP)* | 30c | Không | Không | ChaosMinefield (3 Mìn, 2 Cổng Dịch Chuyển) |
| **F3** | Glacial Chasm · **Cryo Knight Freya** | 950 | Normal | **25** | 185 | 32 *(48 BP)* | 35c | **Frost Staff** (1 lần) | Không | The Needle (Giới hạn 25 nước) |
| **F4** | The Abyssal Void · **Ironclad Boris** | 1100 | Normal | 45 | **210** | 34 *(51 BP)* | 40c | **Mirror Aegis** | **CÓ** | The Void (Vùng chết 3×3 tâm) |
| **F5** | Pyro Volcano · **Pyro Berserker Ignis** | 1250 | Hard | 45 | 265 | 36 *(54 BP)* | 45c | **Flame Blade** (1 lần) | Không | The Arm (Khóa 1 Relic) + Ply 10: StrictCaro |
| **F6** | Gravity Abyss · **Thornguard Vane** | 1300 | Boss | **80** | **290** | 38 *(57 BP)* | 50c | **Thorn Armor** (2 lần, cd 10) | Không | Gravity Drop 15×15 + 6 Đá Cản |
| **F7** | Gobblet Colosseum · **Thunder Archon Raiden** | 1350 | Boss | 45 | **380** | 40 *(60 BP)* | 60c | **Thunder Hammer** (2× mỗi 8 ply) | **CÓ** | Gobblet Stack 15×15 (6 lượt nuốt) + 4 Sấm Sét |
| **F8** | Twin Dragon Mountain · **Shadowblade Kage** | 1450 | Boss | 45 | **420** | 42 *(63 BP)* | 70c | **Flame Blade** (2 lần, cd 8) | Không | Ply 10: Twin Dragon 2×5 *(T1)* |
| **F9** | Mist Fog Citadel · **Frost Empress Sylvan** | 1550 | Boss | 45 | **490** | 44 *(66 BP)* | 85c | **Frost Staff** (2 lần, cd 8) | **CÓ** | Fog of War + Ply 12: Blizzard (đóng băng 3 ô) |
| **F10** | Overlord Celestial Summit · **Overlord Rex** | **1850** | Boss | **34** | **560** | **46** *(69 BP)* | **200c** | **Omni Crown** (2 lần, cd 8, 2× mỗi 8 ply) | **CÓ** | 2×5 *(T1)* + Sụp đổ viền bàn cờ (`Collapse`) + Mở khóa skin `king_dragon` |

*(Ghi chú: Cột `Boss DMG (T2)` ghi sát thương chuẩn và sát thương khi đeo `BloodPact` trong ngoặc `BP`. Tỉ lệ Omen: F1–F2 0%, F3–F5 35%, F6–F8 55%, F9–F10 80%.)*

---

### Phân Tích Từng Tầng (F1 → F10)

#### Tầng 1 (F1) — Verdant Plains · **Apprentice Nova** *(Novice Challenger)*
- **Thông số:** ELO **650** (`Easy`, tỉ lệ mắc lỗi 25%) | Hands: **45** | Boss HP (T2): **120 HP**, Boss DMG: **28** | Thưởng: **25 Xu** | Boss Core: **Không** | Omen: **0%**.
- **Luật & Bàn cờ:** `ClassicCaro` 15×15 chuẩn. Ô đặc biệt: 2 Đá Cản, 2 Ô Vàng, 1 Ô Sấm Sét.
- **Trang bị Boss & Biến chuyển:** Không có.
- **Chiến thuật khắc chế:**
  - *Tower 1.0:* Tập trung lấy trung tâm, ăn 2 Ô Vàng để tích vốn sớm cho Caravan Shop sau F1.
  - *Tower 2.0:* Bạn đã có sẵn **`Cross Sigil (+)`** từ nước 1! Chỉ cần 1 đòn `Sacred Cross (+)` (90 DMG + 1 lượt thêm) nối tiếp bằng `Four Strike` (48 DMG) hoặc 1 Finisher (160 DMG) là hạ gục Nova không mất giọt máu nào để lấy ngay **Rank S** (+15 Xu & +1 Free Reroll).
- **Gợi ý Relic sau tầng:** Ưu tiên Relic kinh tế sớm (`KnightStep`, `AlchemistStone`, `Haggler`, `BountyHunter`) hoặc lõi công sớm (`EmberBrand` để tích tầng sớm từ F1!).

#### Tầng 2 (F2) — Jungle Minefield · **Sentinel Jax** *(Jungle Warden)*
- **Thông số:** ELO **800** (`Easy`) | Hands: **45** | Boss HP (T2): **150 HP**, Boss DMG: **30** | Thưởng: **30 Xu** | Boss Core: **Không** | Omen: **0%**.
- **Luật & Bàn cờ:** `ChaosMinefield` (`BossBlindType.ChaosMinefield`). Bàn cờ sinh **3 Mìn Ẩn (`HiddenMine`)**, **2 Cổng Dịch Chuyển (`WarpPortal`)**, 1 Đá Cản, 2 Ô Vàng, 1 Ô Sấm Sét.
  - Giẫm lên **Mìn Ẩn**: nổ tung tối đa **2 quân bất kỳ liền kề** (cả X lẫn O!).
  - Giẫm lên **Cổng Dịch Chuyển**: nhân bản thêm 1 quân song sinh lên Cổng còn lại (rất dễ tạo bất ngờ nối 5!).
- **Trang bị Boss & Biến chuyển:** Không có.
- **Chiến thuật khắc chế:** Chiếm **Warp Portal** càng sớm càng tốt để ép nhân bản đôi. Nếu đã mua **`Hawk Telescope`** thì bạn thấy toàn bộ 3 quả mìn từ nước 1 để né (hoặc đẩy Boss vào bằng `DominoGauntlet`). Trong T2, 150 HP rơi nhanh chỉ sau 1 Finisher (160 DMG) hoặc 2 nhịp Shape.
- **Gợi ý Relic:** `Telescope`, `DominoGauntlet`, `FateDice`, `OpeningGambit`.

#### Tầng 3 (F3) — Glacial Chasm · **Cryo Knight Freya** *(Frost Knight)*
- **Thông số:** ELO **950** (`Normal`) | Hands: **25** *(rất gấp!)* | Boss HP (T2): **185 HP**, Boss DMG: **32** | Thưởng: **35 Xu** | Boss Core: **Không** | Omen: **35%**.
- **Luật & Bàn cờ:** `TheNeedle` (`ClassicCaro` 15×15) — ép thắng trong **25 nước đi**.
- **Trang bị Boss:** **`FrostStaff`** (1 lần/trận; 2 lần nếu gặp Omen `Relentless`) — dự báo đóng băng ô Open-3/Four nguy hiểm nhất của X trong 2 tick.
- **Chiến thuật khắc chế:**
  - Áp lực lớn nhất ở F3 là **giới hạn 25 Hands** (nếu dính Omen `ShortHands` sẽ tụt xuống chỉ còn **19 Hands**!). Tuyệt đối không đánh chậm hoặc trao đổi phòng thủ kéo dài.
  - Khi Freya dự báo `FreezeCell`, đặt thẳng quân X vào ô đó để phá chiêu (`INTENT COUNTERED!`) hoặc cầm **`ThawCharm`** để biến băng thành bẫy khóa ngược Boss.
- **Gợi ý Relic:** `Hourglass` (+6 Hands), `ThawCharm`, `TwinThreat`, `OpeningGambit`, `WarDrum`.

#### Tầng 4 (F4) — The Abyssal Void · **Ironclad Boris** *(Impenetrable Bastion)*
- **Thông số:** ELO **1100** (`Normal`) | Hands: **45** | Boss HP (T2): **210 HP**, Boss DMG: **34** | Thưởng: **40 Xu** | Boss Core: **CÓ** | Omen: **35%**.
- **Luật & Bàn cờ:** `TheVoid` (`ClassicCaro` 15×15) — vùng trung tâm 3×3 là Vùng Chết (không thể đi qua tâm), buộc giao tranh lệch cánh.
- **Trang bị Boss:** **`MirrorAegis`** — miễn nhiễm hoàn toàn kỹ năng `Bomb` & `Swap`.
- **Chiến thuật khắc chế:**
  - **Mục tiêu số 1: Phá Boss Core!** Vây 3 cạnh trực giao quanh Lõi tím của Boris để nhận **Choáng 1 lượt + 1 lượt đi thêm + 35 Xu** (và **120 Base DMG** ở Tower 2.0 — thổi bay hơn nửa cây máu của Boris!).
  - Do Boris miễn nhiễm Bomb/Swap, đừng phí kỹ năng này; hãy dùng đòn chéo với `DiagonalPrism` hoặc xuyên Đá bằng `SiegeRam`.
- **Gợi ý Relic:** `SiegeRam`, `DiagonalPrism`, `ShatterHammer`, `CrossSigil` / `XBladeCrest` (T2).

#### Tầng 5 (F5) — Pyro Volcano · **Pyro Berserker Ignis** *(Fire Dragon Champion)*
- **Thông số:** ELO **1250** (`Hard`) | Hands: **45** | Boss HP (T2): **265 HP**, Boss DMG: **36** | Thưởng: **45 Xu** | Boss Core: **Không** | Omen: **35%**.
- **Luật & Bàn cờ:** `TheArm` (`ClassicCaro` → biến chuyển thành `StrictCaro`).
  - **Lời nguyền đầu trận (`TheArm`):** Tự động **vô hiệu hóa ngẫu nhiên 1 Relic đang đeo** trong suốt tầng 5!
  - **Mid-Match Shift (Ply 10):** Kích hoạt **Gomoku Seal** — đường 5 bị chặn cả 2 đầu bởi O sẽ **không thắng**.
- **Trang bị Boss:** **`FlameBlade`** (1 lần/trận) — dự báo thiêu hủy 1 quân X chủ lực (`threat ≥ 6.000`).
- **Chiến thuật khắc chế:**
  - Nếu đang giữ bộ 3/3 Set Bonus, hãy cố gắng đeo đủ **4 Relic** (để rủi ro mất 1 Relic không làm gãy toàn bộ build) hoặc có sẵn phương án dự phòng.
  - Sau Ply 10, luôn xây thế **Open-3 / Open-4 mở đầu**; tránh để bị chặn 2 đầu thành hàng 5 vô hiệu.
- **Gợi ý Relic:** `PhantomBridge` (điền khe tạo hàng 5 thoáng), `Counterstrike`, `GuardianAegis`, `BastionSquare` (T2).

#### Tầng 6 (F6) — Gravity Abyss · **Thornguard Vane** *(Abyssal Warlord)*
- **Thông số:** ELO **1300** (`Boss` AI, bắt đầu tính toán mạnh!) | Hands: **80** | Boss HP (T2): **290 HP**, Boss DMG: **38** | Thưởng: **50 Xu** | Boss Core: **Không** | Omen: **55%**.
- **Luật & Bàn cờ:** `GravityDrop` 15×15 — mọi quân cờ đều **rơi xuống ô trống thấp nhất trong cột** (như Connect-4 nhưng nối 5 trên bàn 15×15!). Bàn cờ sinh sẵn **6 Đá Cản** và **2 Ô Vàng** (Đá Cản tạo thành bệ đỡ giữa không trung!).
- **Trang bị Boss:** **`ThornArmor`** (2 lần/trận, hồi chiêu 10 nước Boss) — biến ô đe dọa thành Đá Cản vĩnh viễn.
- **Chiến thuật khắc chế:**
  - Luôn kiểm tra **ô ngay phía trên** trước khi thả quân để không vô tình "lót bệ" cho Vane nối 5 ngay nước sau!
  - `TorusRing` cực kỳ bá đạo ở F6 vì bạn có thể nối ngang vòng qua hai mép trái–phải của bàn cờ rơi tự do!
  - Trong T2, **`BastionSquare (2×2)`** và **`CrossSigil (+)`** cực dễ xếp chồng trong Gravity Drop vì các quân tự rơi sát nhau tạo khối đặc.
- **Gợi ý Relic:** `TorusRing`, `SiegeRam`, `BastionSquare` (T2), `CrossSigil` (T2), `Counterstrike`.

#### Tầng 7 (F7) — Gobblet Colosseum · **Thunder Archon Raiden** *(Thunder God)*
- **Thông số:** ELO **1350** (`Boss` AI) | Hands: **45** | Boss HP (T2): **380 HP**, Boss DMG: **40** | Thưởng: **60 Xu** | Boss Core: **CÓ** | Omen: **55%**.
- **Luật & Bàn cờ:** `GobbletStack` 15×15 — mỗi bên có **6 lượt Nuốt (`GobbleStock = 6`)**, cho phép đặt đè lên quân địch cấp thấp hơn (`Lv.1 → Lv.2 → Lv.3`). Quân `Lv.3` bất khả xâm phạm! Bàn cờ sinh tới **4 Ô Sấm Sét** và **2 Ô Vàng**!
- **Trang bị Boss:** **`ThunderHammer`** — mỗi **8 plies** (hoặc **6 plies** nếu có Omen `Hasty`), Raiden đánh **2 nước liên tiếp**!
- **Chiến thuật khắc chế:**
  - **Cướp 4 Ô Sấm Sét** trước Raiden — nếu để Raiden vừa ăn Sấm Sét vừa dính chu kỳ `ThunderHammer`, Boss sẽ đánh 3 nước liên tiếp cực kỳ nguy hiểm!
  - **Phá Boss Core sớm** để vừa làm Choáng vừa **câm lặng trang bị 4 plies**.
  - Tiết kiệm 6 lượt Gobble để **nuốt ngược quân O chủ lực** của Raiden (vừa phá hàng 4 của Boss, vừa nối hàng cho X trong đúng 1 nước!).
- **Gợi ý Relic:** `GuardianAegis`, `VampireFang` (Phoenix Sigil), `Living Board (Terrain 3/3)`, `EncircleRing` (T2).

#### Tầng 8 (F8) — Twin Dragon Mountain · **Shadowblade Kage** *(Shadow Assassin)*
- **Thông số:** ELO **1450** (`Boss` AI — bắt đầu dùng VCF + 2-ply!) | Hands: **45** | Boss HP (T2): **420 HP**, Boss DMG: **42** | Thưởng: **70 Xu** | Boss Core: **Không** | Omen: **55%**.
- **Luật & Bàn cờ:** `TwinDragon` (`ClassicCaro` 15×15).
  - **Mid-Match Shift (Ply 10):** Đánh thức Song Long — trong **Tower 1.0**, bạn phải hoàn thành **2 đường 5 tách biệt** (chồng tối đa ≤ 3 ô) mới thắng! *(Mẹo T1: Nếu rush thắng trước Ply 10 nhờ `OpeningGambit` + `TwinThreat` + `DiagonalPrism`, trận kết thúc ngay chỉ với 1 đường 5!)*
  - *Trong Tower 2.0:* `RequiredWinLines` giữ ở mức 1 (mỗi Finisher xóa hàng & gây 160+ Base DMG), tổng máu Kage 420 HP cần khoảng 2–3 đòn lớn.
- **Trang bị Boss:** **`FlameBlade`** (2 lần/trận, hồi 8 nước Boss).
- **Chiến thuật khắc chế:** Chia bàn cờ làm 2 mặt trận song song (hoặc 1 đường ngang + 1 đường chéo cắt nhau ở 1 điểm chung) để Kage không thể chặn cùng lúc, đồng thời giảm thiểu thiệt hại khi bị `FlameBlade` thiêu 1 quân.
- **Gợi ý Relic:** `DiagonalPrism`, `TwinThreat`, `OverclockCoil`, `RedTalisman`, `XBladeCrest` (T2).

#### Tầng 9 (F9) — Mist Fog Citadel · **Frost Empress Sylvan** *(Eternal Frost Queen)*
- **Thông số:** ELO **1550** (`Boss` AI — kích hoạt phòng thủ VCF!) | Hands: **45** | Boss HP (T2): **490 HP**, Boss DMG: **44** | Thưởng: **85 Xu** | Boss Core: **CÓ** | Omen: **80%**!
- **Luật & Bàn cờ:** `FogOfWar` (`ClassicCaro` 15×15).
  - **Mid-Match Shift (Ply 12):** **Blizzard** — đóng băng ngẫu nhiên **3 ô chiến thuật** trong 2 lượt tick.
- **Trang bị Boss:** **`FrostStaff`** (2 lần/trận, hồi 8 nước Boss).
- **Chiến thuật khắc chế:**
  - Từ F9 trở đi, **80% có Boss Omen** và AI biết chặn chuỗi VCF (tấn công 4 liên hoàn).
  - **`ThawCharm`** là khắc tinh tuyệt đối của Sylvan (biến toàn bộ Frost Staff của Boss thành tự khóa mình!).
  - Tận dụng **Boss Core** để ngắt nhịp Blizzard + Frost Staff và nhận 120 Base DMG trong T2.
- **Gợi ý Relic:** `ThawCharm`, `CrownOfOmni`, `BulwarkIdol`, `VampireFang`, `MirrorPrism`.

#### Tầng 10 (F10 — TRÙM CUỐI) — Overlord Celestial Summit · **Overlord Rex** *(The Almighty)*
- **Thông số:** ELO **1850** (`Boss` AI — kích hoạt cả **ThreatSpace VCT**!) | Hands: **34** | Boss HP (T2): **560 HP**, Boss DMG: **46** *(69 nếu `BloodPact`)* | Thưởng: **200 Xu + Mở khóa Piece Skin `king_dragon`** | Boss Core: **CÓ** | Omen: **80%**!
- **Luật & Bàn cờ:** `OverlordApex` (`ClassicCaro` 15×15).
  - **Tower 1.0:** Yêu cầu **2 đường 5 tách biệt (`requiredWinLines = 2`)** ngay từ nước 1 trong giới hạn **34 Hands**!
  - **Sụp đổ viền bàn cờ (`hasCollapsingPerimeter = true`):** Tại các mốc ply **10, 18, 20, 30, 40...**, vòng ô ngoài cùng sụp thành Đá Cản và xóa sạch quân nằm trên vòng đó (thu hẹp 15×15 → 13×13 → 11×11...).
- **Trang bị Boss:** **`OmniCrown`** (2 lần/trận, hồi 8 nước Boss):
  - Miễn nhiễm `Bomb` & `Swap`.
  - **Double Move** mỗi 8 plies (6 nếu `Hasty`).
  - Xoay vòng dự báo: `FrostStaff` → `FlameBlade` → `ThornArmor`.
- **Chiến thuật khắc chế:**
  - **Bám chặt khu vực lõi 9×9 ở tâm** — tuyệt đối không xây đường 5 sát viền ngoài (hàng/cột 0, 1, 13, 14) kẻo bị Arena Collapse xóa trắng!
  - **Phá Boss Core trong 6–8 nước đầu** để Choáng Rex + câm lặng `OmniCrown` 4 plies + ép nhịp chủ động.
  - Ở ELO 1850, Rex tính toán VCT rất sắc bén — **`CrownOfOmni`** (-400 ELO → tụt xuống 1450) hoặc **`Defence 3/3 + BulwarkIdol`** (-220 đến -260 ELO) sẽ làm giảm hẳn chiều sâu tính toán của Rex!
  - Trong T2, 560 HP + 34 Hands đòi hỏi ít nhất 1 nhân sát thương mạnh (`WarDrum` / `GlassCannon` / `BloodPact` / `MirrorPrism` + Shape Relic) để hạ gục Rex trong 3–4 đòn lớn.
- **Gợi ý Relic:** `CrownOfOmni`, `OverclockCoil`, `MirrorPrism`, `VampireFang`, `RedTalisman`, `CrossSigil` / `XBladeCrest` (T2).

---

## Phần 4: Bách Khoa Toàn Thư 40 Relics

### 4.1. Thống Kê Phân Bổ Theo Hệ & Độ Hiếm

Toàn bộ cơ sở dữ liệu có đúng **40 Relics**: **36 Relics chung (Tower 1.0 + Tower 2.0)** và **4 Shape Relics độc quyền Tower 2.0**.

| Hệ (Archetype) | Common | Uncommon | Rare | Legendary | Tổng | Trong đó T2 Độc Quyền |
|---|:---:|:---:|:---:|:---:|:---:|:---:|
| **Attack (Tấn Công)** | 0 | 3 | 11 | 1 | **15** | 2 (`CrossSigil`, `XBladeCrest`) |
| **Defence (Phòng Thủ)** | 2 | 2 | 2 | 3 | **9** | 1 (`BastionSquare`) |
| **Economy (Kinh Tế)** | 5 | 2 | 1 | 1 | **9** | 0 |
| **Terrain (Địa Hình)** | 2 | 2 | 1 | 2 | **7** | 1 (`EncircleRing`) |
| **TỔNG CỘNG** | **9** | **10** | **14** | **7** | **40** | **4** |

> **Quy tắc Giá Mua / Giá Bán Hoàn Xu:**
> - **Giá mua chuẩn:** `cost` (giảm 20%, tức `Max(1, cost × 80 / 100)` khi đang đeo **`Haggler's Tag`**).
> - **Giá bán hoàn Xu trong Caravan:** **`cost / 2`** (làm tròn xuống nguyên, ví dụ 45c → hoàn 22c, 55c → hoàn 27c).

---

### 4.2. Hệ Attack (Tấn Công — 15 Relics)

> **Set Bonus Attack (3/3):** `+4 Hands` mỗi tầng + **`Fury Chain`** (1 lần/trận: tạo Fork phá hủy 1 quân O liền kề). Trong T2: Fork Crit thêm `+40 Base DMG` (80 → 120).

| # | Tên Relic (`Enum`) | Độ Hiếm | Mua / Bán | Phạm Vi | Hiệu Ứng Tower 1.0 | Hiệu Ứng / Hệ Số Tower 2.0 | Tương Tác `MirrorPrism` / `OverclockCoil` / `TheArm` | Mẹo Phối Đồ |
|---|---|---|---|---|---|---|---|---|
| 1 | **Prism Lens**<br>(`DiagonalPrism`) | Rare | 45c / 22c | T1 + T2 | Đường **4 quân X chéo mở cả 2 đầu** thắng ngay lập tức! | Finisher theo đường chéo nhận **`+0.40` Mult** (và vẫn kích Finisher bằng chéo 4 mở 2 đầu). | `Mirror`/`Overclock`: không tăng charge (nội tại). `TheArm`: tắt cả 2 hiệu ứng nếu bị chọn. | Cực mạnh với `XBladeCrest` (T2) và build ép chéo ở F4/F8. |
| 2 | **Twin Threat**<br>(`TwinThreat`) | Uncommon | 40c / 20c | T1 + T2 | Tạo **Open-3** nhận ngay **+1 lượt đi thêm** + **15 Xu** (1 lần/trận, tính vào ExtraTurnCap). | Giống T1 — giúp nối chuỗi Open-3 → Finisher/Shape trong 1 nhịp! | `MirrorPrism` / `OverclockCoil` (Slot #1): tăng lên **2 lần/trận**! `TheArm`: bị khóa nếu trúng. | Ghép `OverclockCoil` để nâng cap thêm lượt lên 3 và kích hoạt 2 lần. |
| 3 | **Rune Breaker**<br>(`ShatterHammer`) | Rare | 50c / 25c | T1 + T2 | 1 lần/trận: đặt X cạnh (8 hướng) một quân O (trừ Boss Core) sẽ **đập vỡ & xóa quân O đó**. | Giống T1 — cực hữu ích để phá đường 4 của Boss hoặc mở khoảng trống xếp Shape. | `MirrorPrism` / `OverclockCoil` (Slot #1): tăng lên **2 lần/trận**! `TheArm`: bị khóa nếu trúng. | Đặt ở Slot #1 cùng `OverclockCoil` để đập vỡ 2 thế công của Boss. |
| 4 | **Second Wind**<br>(`SecondWind`) | Uncommon | 30c / 15c | T1 + T2 | **DÙNG 1 LẦN (Single Use).** Khi cạn Hands, Relic tự hủy và cấp ngay **+10 Hands**. | Giống T1 — bảo hiểm cực rẻ khi gặp Omen `ShortHands` hoặc F3 (25 Hands) / F10 (34 Hands). | Không bị tăng charge bởi `Mirror`/`Overclock`. `TheArm`: vẫn tiêu thụ được từ túi đồ khi hết Hands. | Mua trước F3 và F10 nếu build của bạn không có `Hourglass`. |
| 5 | **Opening Gambit**<br>(`OpeningGambit`) | Rare | 45c / 22c | T1 + T2 | Quân X **thứ 3** đặt trong trận tặng ngay **+1 lượt đi thêm** (1 lần/trận). | Giống T1 — giúp hoàn thành `CrossSigil (+)` hoặc `BastionSquare` cực nhanh ngay khai cuộc! | `MirrorPrism` / `OverclockCoil` (Slot #1): kích hoạt ở cả **quân thứ 3 VÀ quân thứ 6**! `TheArm`: tắt nếu trúng. | Tuyệt chiêu rush thắng trước Ply 10 ở F5/F8 trong Tower 1.0! |
| 6 | **Glass Cannon**<br>(`GlassCannon`) | Rare | 40c / 20c | T1 + T2 | **-8 Hands** (tối thiểu còn 12 Hands), bù lại cứ mỗi **12 quân X** đặt ra tặng **+1 lượt đi thêm** (tính vào ExtraTurnCap). | Thêm hệ số **`+0.60` Mult** cho mọi đòn sát thương! (Hiệu ứng -8 Hands & thêm lượt mỗi 12 quân giữ nguyên). | `MirrorPrism`: giảm chu kỳ thêm lượt từ mỗi **12** xuống mỗi **6 quân X**! `TheArm`: tắt cả buff lẫn debuff -8 Hands! | Ghép với `Hourglass` (+6) hoặc Attack 3/3 (+4) để triệt tiêu nhược điểm -8 Hands. |
| 7 | **War Drum**<br>(`WarDrum`) | Uncommon | 35c / 17c | T1 + T2 | **+2 Hands** cho mỗi Attack Relic đang sở hữu (tính cả chính nó: 1→+2, 3→+6, 4→+8). | Thêm **`+0.20` Mult cho mỗi Attack Relic** sở hữu (tối đa **+0.80 Mult** khi full 4 Attack!). | Không chịu ảnh hưởng `MirrorPrism`. `TheArm`: mất hiệu ứng nếu bị vô hiệu. | Trụ cột bắt buộc của mọi giáo án **Attack 3/3** ở cả T1 lẫn T2! |
| 8 | **Ember Brand**<br>(`EmberBrand`) | Rare | 40c / 20c | T1 + T2 | Tích lũy **+1 Hands** cho mỗi tầng vượt qua kể từ khi đeo (tối đa **+8 Hands**). Mất Tim sẽ reset về 0. | Ngoài +Hands, cộng thêm **`+15 × EmberGrowth` Base DMG** cho mọi đòn đánh (tối đa **+120 Base DMG** ở 8 tầng!). | Không nhân đôi qua `MirrorPrism`. `TheArm`: tạm tắt hiệu ứng trong F5 nhưng **không** mất chỉ số tích lũy. | Mua càng sớm càng tốt (F1–F3); tới F9–F10 thành nguồn sát thương phẳng lớn nhất game! |
| 9 | **Sand Hourglass**<br>(`Hourglass`) | Uncommon | 30c / 15c | T1 + T2 | **+6 Hands** cố định trên mọi tầng! | Giống T1 — giúp dư dả nước đi để kiếm **Rank S** (thắng trong ≤ 65% tổng Hands!). | **`MirrorPrism`**: cộng thêm +6 Hands nữa (**tổng +12 Hands**)! `TheArm`: tắt nếu trúng. | Ghép `MirrorPrism` → `Hourglass` ở F3/F10 giúp biến màn gấp rút thành sân chơi rộng rãi. |
| 10 | **Counterstrike**<br>(`Counterstrike`) | Rare | 50c / 25c | T1 + T2 | Chặn 1 đường 4 hoặc Fork của Boss (`defScore ≥ 22.000`) tặng ngay **+1 lượt đi thêm** + **15 Xu** (1 lần/trận). | Giống T1 — kết hợp hoàn hảo với **`Parry Counter`** (vừa nhận +15/+25 Shield, 30 Base DMG vừa phản công ngay lập tức!). | `MirrorPrism` / `OverclockCoil` (Slot #1): tăng lên **2 lần/trận**! `TheArm`: tắt nếu trúng. | Chống các Boss đánh gắt như F7 Raiden, F8 Kage, F10 Rex. |
| 11 | **Overclock Coil**<br>(`OverclockCoil`) | Legendary | 65c / 32c | T1 + T2 | **SLOT ORDER:** Relic ở **Slot #1** được kích hoạt **+1 lần/trận**, và nâng **giới hạn thêm lượt từ Relic (`ExtraTurnCap`) từ 2 → 3**. | Giữ nguyên hiệu ứng T1 + khi Relic ở **Slot #1** kích hoạt đòn tấn công/Shape, nhận thêm **`+0.35` Mult**! | Không tự buff chính nó (đừng đặt `OverclockCoil` ở Slot #1!). `TheArm`: tắt toàn bộ nếu trúng. | Luôn đặt **Slot #4** (hoặc #2–#4), nhường **Slot #1** cho `CrossSigil`, `XBladeCrest`, `TwinThreat` hoặc `PhantomBridge`! |
| 12 | **Domino Gauntlet**<br>(`DominoGauntlet`) | Rare | 45c / 22c | T1 + T2 | **RULE-BENDER.** 1 lần/trận: đặt X cạnh trực giao 1 quân O (trừ Boss Core) sẽ **đẩy lùi quân O đó 1 ô về phía sau** (nếu ô sau trống & không Đá/Băng). Đẩy trúng Mìn Ẩn sẽ kích nổ mìn & thưởng **+15 Xu**! | Giống T1 — phá hỏng thế 4 của Boss hoặc đẩy O vào đúng vị trí để `EncircleRing` nuốt! | `MirrorPrism` / `OverclockCoil` (Slot #1): tăng lên **2 lần/trận**! `TheArm`: tắt nếu trúng. | Combo cực dị ở F2 (`ChaosMinefield`) hoặc đi chung với `MinePlanter` + `Telescope`! |
| 13 | **Phantom Bridge**<br>(`PhantomBridge`) | Rare | 55c / 27c | T1 + T2 | **RULE-BENDER.** 1 lần/trận: khi X tạo hàng 5 còn thiếu đúng 1 ô trống (`XX_XX`, `X_XXX`, `XXX_X`), tự động **hiện hình 1 quân X Ảo lấp vào khe trống** để hoàn thành hàng 5 thắng ngay (+20 Xu)! | Tương tự T1: hoàn thành ngay **Caro Finisher (160+ Base DMG)** dù còn thiếu 1 khe trống! | `MirrorPrism` / `OverclockCoil` (Slot #1): tăng lên **2 lần/trận**! `TheArm`: tắt nếu trúng. | Một trong những Relic kết liễu mạnh nhất F8 & F10 — Boss không kịp chặn hàng có khe! |
| 14 | **Cross Sigil (+)**<br>(`CrossSigil`) | Rare | 45c / 22c | **Độc quyền T2** | *(Bị loại khỏi pool Draft của Tower 1.0)* | **SHAPE (+):** Xếp 5 quân X hình dấu `+` gây **90 Base DMG (Crit)**, xóa 5 quân hình `+` và tặng **+1 lượt đi thêm** *(tuân thủ ExtraTurnCap 2, hoặc 3 với `OverclockCoil`)*. Trang bị sẵn đầu mọi Run T2! | **`MirrorPrism`**: tăng sát thương **90 → 140 Base DMG**!<br>**`OverclockCoil` (Slot #1)**: thêm **`+0.35` Mult** & tăng Turn Cap lên 3! | Giữ `CrossSigil` ở Slot #1 (cùng `OverclockCoil`) hoặc đặt ngay phải `MirrorPrism`! |
| 15 | **X-Blade Crest (×)**<br>(`XBladeCrest`) | Rare | 55c / 27c | **Độc quyền T2** | *(Bị loại khỏi pool Draft của Tower 1.0)* | **SHAPE (×):** Xếp 5 quân X hình chữ `×` chéo gây **110 Base DMG (Crit)**, xóa hình `×` và **đập vỡ 1 quân O bất kỳ** trong phạm vi 5×5 quanh tâm (trừ Boss Core)! | **`MirrorPrism`**: tăng sát thương **110 → 165 Base DMG**!<br>**`OverclockCoil` (Slot #1)**: thêm **`+0.35` Mult**! | Sát thương cơ bản cao nhất trong 4 Shape Relics — phối `MirrorPrism` + `WarDrum` thổi bay Boss cuối! |

---

### 4.3. Hệ Defence (Phòng Thủ — 9 Relics)

> **Set Bonus Defence (3/3):** Boss `-100 ELO` + **`Bastion Counter`** (1 lần/trận: chặn đường 4 đóng băng ô đe dọa mạnh nhất của Boss trong 2 lượt). Trong T2: khởi đầu tầng với `+15 Shield` và `Parry Counter` tăng từ `+15 → +25 Shield`.

| # | Tên Relic (`Enum`) | Độ Hiếm | Mua / Bán | Phạm Vi | Hiệu Ứng Tower 1.0 | Hiệu Ứng / Hệ Số Tower 2.0 | Tương Tác `MirrorPrism` / `OverclockCoil` / `TheArm` | Mẹo Phối Đồ |
|---|---|---|---|---|---|---|---|---|
| 16 | **Guardian Aegis**<br>(`GuardianAegis`) | Rare | 55c / 27c | T1 + T2 | 1 lần/trận: trước lượt Boss, nếu Boss có ô thắng ngay (nối 5), Relic tự động **đóng băng ô đó 2 lượt**. | Giống T1 — chặn đứng 1 cú Boss Finisher ngay từ trứng nước (không mất Shield/HP!). | `MirrorPrism` / `OverclockCoil` (Slot #1): tăng lên **2 lần/trận**! `TheArm`: tắt nếu trúng. | Cực kỳ quý khi đối mặt Double Move của F7 Raiden & F10 Rex. |
| 17 | **Phoenix Sigil**<br>(`VampireFang`) | Legendary | 70c / 35c | T1 + T2 | **Lethal Save (1 lần/trận):** Khi Boss vừa nối 5 thắng, ngọn lửa thiêng **thiêu hủy quân thắng của Boss**, đóng băng ô đó 2 lượt và trả lượt lại cho X! | **Hiệu ứng kép cực mạnh:**<br>1) **Hút máu +15 HP** trên mọi **Big Strike** (Finisher, Shape, Fork, Boss Core Shatter)!<br>2) **1 lần/trận:** Nếu Boss Finisher hạ X về 0 HP, hồi sinh ngay ở **15 HP** (`PHOENIX REVIVE!`). | Không tăng số lần hồi sinh bằng `Mirror`/`Overclock`. `TheArm`: tắt nếu trúng. | Relic **S+ Tier** ở cả 2 chế độ: T1 chống chết oan, T2 giúp hồi máu vĩnh viễn lấy Rank S! |
| 18 | **Red Talisman**<br>(`RedTalisman`) | Legendary | 60c / 30c | T1 + T2 | **DÙNG 1 LẦN.** Khi Boss thắng, Relic cháy thành tro, **xóa sạch toàn bộ hàng 5 thắng của Boss**, đóng băng toàn bộ 5 ô đó 2 lượt và trả lượt cho X! | **DÙNG 1 LẦN.** Khi Boss tung Boss Finisher: **chặn 100% sát thương**, xóa hàng O và **phản ngược 100 DMG thẳng vào Boss HP**! | Không nhân đôi (Single Use). `TheArm`: tắt nếu trúng. | Giữ làm lá bài tẩy cho F8–F10; trong T2 có thể kết liễu ngược Boss luôn! |
| 19 | **Crimson Ward**<br>(`CrimsonWard`) | Rare | 50c / 25c | T1 + T2 | **DÙNG 1 LẦN.** Nếu thua tầng, Relic tự vỡ để **bảo vệ Tim (`Lives` không bị trừ)**, giữ nguyên `EmberGrowth` và cho phép đánh lại tầng đó! | **DÙNG 1 LẦN.** Khi Boss Finisher hạ X về 0 HP, Relic vỡ và **cứu sống X với 25 HP** (kích hoạt trước cả `VampireFang` và `Last Stand`)! | Không nhân đôi (Single Use). `TheArm`: vẫn bảo vệ Tim khi thua tầng ở T1. | Bảo hiểm vàng cho Run Sudden Death ở Tower 1.0! |
| 20 | **Thaw Charm**<br>(`ThawCharm`) | Common | 25c / 12c | T1 + T2 | Đảo ngược băng của Boss: mọi ô bị `FrostStaff` / `OmniCrown` đóng băng sẽ **chỉ khóa Boss O**, còn **Player X vẫn đặt quân bình thường**! | Giống T1 — phá hoàn toàn chiến thuật đóng băng của F3 Freya, F9 Sylvan & F10 Rex. | Nội tại, không cần `Mirror`/`Overclock`. `TheArm`: tắt nếu trúng. | Giá siêu rẻ (25c), mua ở F2 hoặc F8 là "miễn phí" qua F3/F9 và kích hoạt Defence 3/3 dễ dàng! |
| 21 | **Overlord Crown**<br>(`CrownOfOmni`) | Legendary | 80c / 40c | T1 + T2 | Giảm sức mạnh AI của Boss đi **-400 ELO** (giảm phòng thủ & tăng sai sót) + thưởng thêm **+30 Xu** mỗi lần thắng tầng! | Giống T1 — đồng thời giảm độ chính xác chặn Shape của `XOTower2AI` (vì độ chính xác tính theo ELO sau khi trừ 400)! | Nội tại, không cần `Mirror`/`Overclock`. `TheArm`: tắt nếu trúng. | Relic đắt nhất game (80c) nhưng đáng từng xu cho F9–F10. |
| 22 | **Chrono Pocket**<br>(`ChronoPocket`) | Common | 25c / 12c | T1 + T2 | Cấp **+2 lượt Undo miễn phí** mỗi đầu tầng (không tốn kho Undo hay xem quảng cáo). | Giống T1 — cực hữu ích để sửa sai khi vô tình mở đường cho Boss Finisher. | **`MirrorPrism`**: tăng lên **4 Undo miễn phí/tầng**! `TheArm`: 0 Undo miễn phí nếu bị khóa. | Món Defence giá rẻ 25c giúp hoàn thiện nhanh bộ **Defence 3/3**. |
| 23 | **Bulwark Idol**<br>(`BulwarkIdol`) | Uncommon | 35c / 17c | T1 + T2 | Giảm sức mạnh Boss **-40 ELO cho mỗi Defence Relic** đang sở hữu (3 Defence = -120 ELO + -100 ELO từ Set = **-220 ELO**!). | Thêm hiệu ứng cực mạnh: **+20 Starting Shield mỗi Defence Relic** đầu trận! (3 Defence = 60 + 15 Set = **75 Shield ngay đầu trận**!). | Nội tại, không cần `Mirror`/`Overclock`. `TheArm`: tắt nếu trúng. | Trái tim của build **Tank Shield bất tử** ở Tower 2.0! |
| 24 | **Bastion Square (2×2)**<br>(`BastionSquare`) | Uncommon | 40c / 20c | **Độc quyền T2** | *(Bị loại khỏi pool Draft của Tower 1.0)* | **SHAPE (2×2):** Xếp 4 quân X thành ô vuông `2×2` để nhận **+25 Shield** (tối đa 120), gây **35 Base DMG** và xóa khối `2×2` đó! | **`MirrorPrism`**: tăng lên **+40 Shield & 55 Base DMG**!<br>**`OverclockCoil` (Slot #1)**: thêm **`+0.35` Mult**! | Shape dễ ghép nhất (chỉ cần 4 quân!) — giúp tích đầy 120 Shield lấy **Rank S** liên tục! |

---

### 4.4. Hệ Economy (Kinh Tế — 9 Relics)

> **Set Bonus Economy (3/3):** `+25%` Xu thưởng tầng + **`Golden Interest`** (`+1 Hands` cho mỗi 200 Xu đang giữ, tối đa `+4 Hands` tại ≥ 800 Xu).

| # | Tên Relic (`Enum`) | Độ Hiếm | Mua / Bán | Phạm Vi | Hiệu Ứng Tower 1.0 | Hiệu Ứng / Hệ Số Tower 2.0 | Tương Tác `MirrorPrism` / `OverclockCoil` / `TheArm` | Mẹo Phối Đồ |
|---|---|---|---|---|---|---|---|---|
| 25 | **Dragon Edge**<br>(`KnightStep`) | Common | 25c / 12c | T1 + T2 | Mỗi quân X đặt cách một quân X trước đó đúng **1 nước Mã cờ vua** (`±1, ±2` hoặc `±2, ±1`) kiếm ngay **+10 Xu**! | Giữ nguyên +10 Xu + nếu nước đi đó gây sát thương, cộng thêm **+25 Base DMG**! | **`MirrorPrism`**: tăng lên **+20 Xu** mỗi nước Mã và **+40 Base DMG** ở T2! `TheArm`: tắt nếu trúng. | Cỗ máy in tiền đỉnh nhất F1–F5; một trận dài kiếm dễ 100–200 Xu! |
| 26 | **Alchemist Core**<br>(`AlchemistStone`) | Common | 30c / 15c | T1 + T2 | Cứ mỗi **4 quân X** bạn đặt, biến ô đó thành Ô Vàng và tự động thưởng ngay **+10 Xu**. | Giống T1 — nguồn Xu ổn định giúp mua Campfire Heal & Relic Legendary. | **`MirrorPrism`**: tăng thưởng mỗi 4 nước lên **+20 Xu**! `TheArm`: tắt nếu trúng. | Phối tốt với `KnightStep` và `MerchantCrown` để kích Economy 3/3 sớm. |
| 27 | **Oracle Compass**<br>(`BountyHunter`) | Common | 25c / 12c | T1 + T2 | Ô Vàng (`GoldBonus`) thưởng **gấp đôi Xu (40c thay vì 20c)** + tự động **đánh dấu gợi ý nước đi tối ưu nhất** miễn phí mỗi lượt X! | Giống T1 — vừa farm tiền cực nhanh vừa không bao giờ bỏ sót đường chặn 4 của Boss! | Nội tại, không cần `Mirror`/`Overclock`. `TheArm`: tắt nếu trúng. | Ghép với `FateDice` (+3 Ô Vàng) + `Terrain 3/3` để farm 160–240 Xu mỗi tầng! |
| 28 | **Fortune Scroll**<br>(`FortuneScroll`) | Common | 25c / 12c | T1 + T2 | **DÙNG 1 LẦN.** Chiến thắng tầng tiếp theo nhận **×3 (gấp ba) Xu thưởng tầng**! | Giống T1 — dùng ở F9 (85→255c) hoặc F10 (200→600c), cộng dồn sau `BloodPact` / `CursedCoin` / `Wealthy`! | Không nhân đôi (Single Use). *(Lưu ý: xem Roadmap Tháp KHÔNG tiêu hao Relic này; chỉ tiêu khi thắng thực sự!)* | Mua trước tầng có Omen **`Wealthy`** hoặc tầng cao (F7–F10) để thu lãi hàng trăm Xu! |
| 29 | **Haggler's Tag**<br>(`Haggler`) | Common | 25c / 12c | T1 + T2 | Mọi Relic trong Caravan Shop được **giảm giá 20%** (`cost × 80 / 100`). | Giống T1 — mua Relic Legendary 80c chỉ còn 64c! | Không áp dụng trong trận nên không bị ảnh hưởng bởi `TheArm` hay `MirrorPrism`. | Mua ở F1–F2, tiết kiệm 30–60 Xu xuyên suốt Run rồi bán lại ở F8–F9 lấy ô cho đồ cuối! |
| 30 | **Cursed Coin**<br>(`CursedCoin`) | Uncommon | 30c / 15c | T1 + T2 | Boss mạnh thêm **+150 ELO**, bù lại thưởng Xu tầng tăng **+50%**. | Giống T1 — nhớ cẩn thận vì +150 ELO có thể nâng bậc chính xác chặn Shape của `XOTower2AI`! | Nội tại, áp dụng khi sinh Blind. | Rất lời ở F1–F5 khi Boss còn yếu; có thể bán đi trước F9–F10 để tránh Boss quá mạnh. |
| 31 | **Merchant's Crown**<br>(`MerchantCrown`) | Uncommon | 35c / 17c | T1 + T2 | **+10% Xu thưởng tầng** cho mỗi Economy Relic sở hữu (3 Economy = +30% + 25% Set = **+55% Xu tầng**!). | Giống T1 — nuôi kinh tế thoải mái để Reroll & hồi máu Campfire. | Nội tại. | Ghép với `KnightStep` + `BountyHunter` hoặc `BloodPact` cho bộ **Economy 3/3**. |
| 32 | **Mirror Prism**<br>(`MirrorPrism`) | Rare | 55c / 27c | T1 + T2 | **SLOT ORDER.** Sao chép & nhân đôi hiệu ứng hoặc số lần kích hoạt của Relic nằm **ngay bên phải nó**! | Nhân đôi sức mạnh cực khủng cho cả **4 Shape Relics** (`CrossSigil` 90→140, `XBladeCrest` 110→165, `BastionSquare` 35/25→55/40, `EncircleRing` 85/12→130/20)! | Kéo-thả đặt ở **Slot #1, #2 hoặc #3** (đừng đặt Slot #4 vì bên phải trống!). Không buff được `OverclockCoil`. `TheArm`: tắt nếu trúng. | Relic **linh hoạt & mạnh nhất nhì game** — biến mọi Relic chủ lực thành phiên bản siêu cấp! |
| 33 | **Blood Pact**<br>(`BloodPact`) | Legendary | 50c / 25c | T1 + T2 | **HIGH-RISK PACT.** Cả 2 bên chỉ cần **4 quân liên tiếp** là thắng (`WinLength = 4`) + thưởng Xu tầng **+100% (×2)**! | Cả 2 bên tung Finisher ở **4-in-a-row**! Người chơi nhận **`+0.50` Mult**, nhưng sát thương Boss Finisher cũng tăng **×1.5**! | Nội tại (`WinLength` giảm ngay lúc khởi tạo bàn cờ). `TheArm`: tắt nếu trúng. | Đánh cực nhanh & bùng nổ! Phối với `OpeningGambit` + `TwinThreat` để kết liễu trước khi Boss kịp nối 4! |

---

### 4.5. Hệ Terrain (Địa Hình — 7 Relics)

> **Set Bonus Terrain (3/3):** `+2` Ô Vàng gần tâm đầu trận + **`Living Board`** (mỗi khi ăn bất kỳ Ô Đặc Biệt nào, bàn cờ tự mọc thêm 1 Ô Vàng hoặc Ô Sấm Sét mới trong bán kính 3 ô!).

| # | Tên Relic (`Enum`) | Độ Hiếm | Mua / Bán | Phạm Vi | Hiệu Ứng Tower 1.0 | Hiệu Ứng / Hệ Số Tower 2.0 | Tương Tác `MirrorPrism` / `OverclockCoil` / `TheArm` | Mẹo Phối Đồ |
|---|---|---|---|---|---|---|---|---|
| 34 | **Mine Planter**<br>(`MinePlanter`) | Common | 30c / 15c | T1 + T2 | Gài thêm **2 Mìn Ẩn (`HiddenMine`)** lên bàn cờ mỗi đầu trận. Bất kỳ quân nào giẫm lên đều kích nổ tối đa 2 quân liền kề! | Giống T1 — phá đội hình Boss trên các bàn cờ chật hẹp. | Nội tại lúc sinh bàn cờ. `TheArm`: không sinh mìn nếu bị khóa. | Bắt buộc nên đi kèm **`Hawk Telescope`** (để bạn né mìn) và **`DominoGauntlet`** (đẩy Boss vào mìn!). |
| 35 | **Hawk Telescope**<br>(`Telescope`) | Uncommon | 35c / 17c | T1 + T2 | **Soi sáng toàn bộ Mìn Ẩn** trên bàn cờ ngay từ nước đi đầu tiên! | Giống T1. | Nội tại hiển thị. `TheArm`: tắt nếu trúng. | Khắc chế cứng F2 (`Jungle Minefield`) và combo cùng `MinePlanter`. |
| 36 | **Fate Dice**<br>(`FateDice`) | Common | 25c / 12c | T1 + T2 | Sinh **3 Ô Vàng (`GoldBonus`)** trong phạm vi 3 ô quanh tâm bàn cờ mỗi đầu trận. | Giống T1 — cực dễ gom Xu ngay trong lúc giao tranh ở tâm bàn cờ! | Nội tại lúc sinh bàn cờ. | Phối với `BountyHunter` (40c/ô = 120c/trận!) và `CartographerEye` + Terrain 3/3! |
| 37 | **Siege Ram**<br>(`SiegeRam`) | Rare | 50c / 25c | T1 + T2 | 1 lần/trận: được phép **đặt quân X trực tiếp lên ô Đá Cản (`RockObstacle`)** để đập nát nó! | Giống T1 — xuyên qua vùng Đá để hoàn thành Finisher hoặc Shape! | `MirrorPrism` / `OverclockCoil` (Slot #1): tăng lên **2 lần/trận**! `TheArm`: tắt nếu trúng. | Siêu khắc chế F4 (`The Void`), F6 (`ThornArmor` + 6 Đá) và F10 (`Collapsing Arena`)! |
| 38 | **Cartographer's Eye**<br>(`CartographerEye`) | Uncommon | 30c / 15c | T1 + T2 | Sinh **+1 Ô Vàng gần tâm** cho mỗi Terrain Relic sở hữu (3 Terrain + `FateDice` = `3 + 3 + 2 Set = 8 Ô Vàng`!). | Giống T1 — kích hoạt liên hoàn **`Living Board`** mọc thêm đầy Ô Sấm Sét! | Nội tại lúc sinh bàn cờ. | Trụ cột của bộ **Terrain 3/3 Living Board**! |
| 39 | **Torus Ring**<br>(`TorusRing`) | Legendary | 60c / 30c | T1 + T2 | **RULE-BENDER.** Các đường **ngang (`Horizontal`)** của quân X **nối xuyên qua hai mép trái–phải** bàn cờ (cột 14 liền với cột 0!) để thắng! | Giống T1 — tạo các cú **Caro Finisher xuyên mép** mà Boss gần như không thể đọc trước! | Nội tại. `TheArm`: tắt nếu trúng. | Cực mạnh ở F6 (`GravityDrop`) và F1–F9 (tránh F10 vì viền ngoài sẽ bị sụp đổ thành Đá!). |
| 40 | **Encircle Ring (◇)**<br>(`EncircleRing`) | Legendary | 55c / 27c | **Độc quyền T2** | *(Bị loại khỏi pool Draft của Tower 1.0)* | **SHAPE (◇ — Cờ Vây):** Bao vây **cả 4 cạnh trực giao** quanh 1 quân O (trừ Boss Core) để **nuốt chửng quân O đó**, gây **85 Base DMG (Crit)** và **hồi +12 HP**! *(Quân X vây xung quanh KHÔNG bị xóa!)* | **`MirrorPrism`**: tăng lên **130 Base DMG & +20 HP**!<br>**`OverclockCoil` (Slot #1)**: thêm **`+0.35` Mult**! | Lợi thế khổng lồ: **không xóa 4 quân X của bạn**, nên bạn vừa nuốt O, vừa hồi máu, vừa giữ nguyên thế cờ để nối tiếp Finisher! |

---

### 4.6. Tiêu Điểm 4 Shape Relics Độc Quyền Tower 2.0 (Kèm Sơ Đồ Lưới 3×3)

Các Shape Relics chỉ xuất hiện trong **Tower 2.0** (`XOTower2Combat.IsShapeRelic`). Thứ tự ưu tiên kiểm tra khi 1 nước X hoàn thành nhiều hình cùng lúc: **`CrossSigil (+)` → `XBladeCrest (×)` → `BastionSquare (2×2)`**, sau đó **`EncircleRing (◇)`** kiểm tra độc lập ngay cả khi X đã bị xóa!

#### 1. `Cross Sigil (+)` — Thập Tự Thánh *(Attack · Rare · 45c · Trang bị sẵn đầu Run T2)*
- **Hiệu ứng:** **90 Base DMG (Crit)** (`140` với `MirrorPrism`) + **+1 Lượt đi thêm** *(tuân theo ExtraTurnCap: 2, hoặc 3 với `OverclockCoil`)* + **Xóa 5 quân X hình `+`**.
```text
  .   X   .
  X  [X]  X     -->  SACRED CROSS (+): 90 DMG (140 Mirror) + 1 TURN!
  .   X   .
```

#### 2. `X-Blade Crest (×)` — Song Đao Chữ X *(Attack · Rare · 55c)*
- **Hiệu ứng:** **110 Base DMG (Crit)** (`165` với `MirrorPrism`) + **Đập vỡ 1 quân O** trong phạm vi 5×5 quanh tâm (trừ Boss Core) + **Xóa 5 quân X hình `×`**.
```text
  X   .   X
  .  [X]  .     -->  EXECUTION (x): 110 CRIT DMG (165 Mirror) + SHATTER 1 O!
  X   .   X
```

#### 3. `Bastion Square (2×2)` — Pháo Đài Vuông *(Defence · Uncommon · 40c)*
- **Hiệu ứng:** **+25 Shield** (`+40` với `MirrorPrism`) + **35 Base DMG** (`55` với `MirrorPrism`) + **Xóa 4 quân X khối `2×2`**.
```text
  X   X   .
  X  [X]  .     -->  IRON BASTION (2x2): +25 SHIELD (+40 Mirror) + 35 DMG!
  .   .   .
```

#### 4. `Encircle Ring (◇)` — Vòng Vây Cờ Vây *(Terrain · Legendary · 55c)*
- **Hiệu ứng:** **Nuốt & xóa quân O ở giữa** (trừ Boss Core) + **85 Base DMG (Crit)** (`130` với `MirrorPrism`) + **Hồi +12 HP** (`+20` với `MirrorPrism`). **4 quân X bao vây vẫn giữ nguyên trên bàn cờ!**
```text
  .   X   .
  X  (O)  X     -->  ENCIRCLEMENT (Go): NUỐT (O), 85 DMG (130 Mirror), +12 HP!
  .   X   .          (4 quân X xung quanh KHÔNG bị xóa!)
```

---

## Phần 5: 5 Giáo Án Build Relic Mạnh Nhất (Meta Builds)

> Mỗi giáo án đều ghi rõ **thứ tự kéo-thả Slot `#1 → #4`** trong Caravan Shop để tối ưu hóa `Overclock Coil` (buff **Slot #1**) và `Mirror Prism` (buff **ô ngay bên phải nó**).

### Build 1: "Thần Tốc Kết Liễu" — Extra-Turn Rush *(Tower 1.0 · Phá F3/F8/F10)*
- **Thứ tự Slot:**
  1. **Slot #1:** `Opening Gambit` *(nhận buff `OverclockCoil` → kích hoạt ở cả nước X thứ 3 & thứ 6!)*
  2. **Slot #2:** `Mirror Prism` *(nhân đôi ô #3)*
  3. **Slot #3:** `Twin Threat` *(2 lần/trận tạo Open-3 được thêm lượt!)*
  4. **Slot #4:** `Overclock Coil` *(nâng giới hạn Extra Turn Cap từ 2 → 3 + kích hoạt Attack 3/3 `Fury Chain` +4 Hands!)*
- **Sức mạnh:** 3 Attack Relics kích **Attack 3/3 (+4 Hands + Fury Chain)** và tối đa **3 lượt đi liên tiếp thưởng thêm** mỗi trận! Bạn có thể rush thắng F5/F8 **trước Ply 10** trước khi Boss kịp kích hoạt biến chuyển giữa trận.

### Build 2: "Huyết Ước 4-Quân Bùng Nổ" — Blood Pact Blitz *(Tower 1.0 & Tower 2.0)*
- **Thứ tự Slot:**
  1. **Slot #1:** `Phantom Bridge` *(nhận `OverclockCoil`: 2 lần/trận tự lấp khe tạo hàng 4 thắng/Finisher!)*
  2. **Slot #2:** `Blood Pact` *(giảm WinLength xuống 4 + thưởng +100% Xu + `+0.50` Mult ở T2)*
  3. **Slot #3:** `VampireFang` *(Phoenix Sigil: bảo hiểm tuyệt đối chống Boss nối 4 bất ngờ + hút 15 HP ở T2)*
  4. **Slot #4:** `Overclock Coil` *(hoặc `War Drum` nếu muốn dồn sát thương tối đa ở T2)*
- **Sức mạnh:** Chỉ cần 3 quân X cách 1 khe trống (`XX_X` hoặc `X_XX`) là `Phantom Bridge` tự kích hoạt hàng 4 ngay lập tức! Tiền thưởng tầng ×2 giúp mua sắm thoải mái suốt 10 tầng.

### Build 3: "Pháo Đài Bất Tử" — Defence Tank & Anti-Boss *(Tower 1.0 & Tower 2.0 · S-Rank Farmer)*
- **Thứ tự Slot:**
  1. **Slot #1:** `Mirror Prism` *(nhân đôi ô #2)*
  2. **Slot #2:** `Bastion Square (2×2)` *(T2: +40 Shield & 55 DMG mỗi lần xếp 2×2!)* — *(Ở T1 thay bằng `Guardian Aegis` để có 2 lần tự đóng băng ô thắng của Boss!)*
  3. **Slot #3:** `Bulwark Idol` *(T1/T2: Boss -120 ELO; T2: khởi đầu với **75 Shield** cùng Defence 3/3!)*
  4. **Slot #4:** `Overlord Crown` *(hoặc `Phoenix Sigil` / `Thaw Charm` tùy tầng — kích hoạt **Defence 3/3** giảm thêm -100 ELO = tổng **-620 ELO Boss** nếu dùng Overlord Crown!)*
- **Sức mạnh:** Boss yếu hơn tới hơn 600 ELO (Overlord Rex F10 tụt xuống mức ~1230 ELO!), trong T2 bạn mở màn với **75 Shield** và liên tục bồi thêm +40 Shield từ `Bastion Square` → **không mất 1 giọt máu nào**, farm **Rank S + Free Reroll** liên tục!

### Build 4: "Siêu Đại Pháo Balatro ×3.5" — Shape One-Shot *(Độc Quyền Tower 2.0)*
- **Thứ tự Slot:**
  1. **Slot #1:** `X-Blade Crest (×)` *(hoặc `Cross Sigil (+)`: nhận `+0.35` Mult từ `OverclockCoil`!)*
  2. **Slot #2:** `Mirror Prism` *(nếu muốn đẩy Base DMG lên 165 cho `X-Blade`, đặt `Mirror Prism` ở Slot #1 và `X-Blade` ở Slot #2, rồi đặt `War Drum` ở Slot #3 và `Glass Cannon` ở Slot #4!)*
  3. **Slot #3:** `War Drum` *(+0.20 Mult × 3 Attack = **+0.60 Mult** + 6 Hands!)*
  4. **Slot #4:** `Glass Cannon` *(**+0.60 Mult**; tổng kết hợp `Attack 3/3` + `Ember Brand` hoặc `Overclock Coil` dễ chạm trần ×2.5–×3.5!)*
- **Phép tính thực chiến (Slot #1 `Mirror Prism` → Slot #2 `X-Blade Crest` → Slot #3 `War Drum` → Slot #4 `Glass Cannon`):**
  - `X-Blade Crest` (được `Mirror Prism` buff): **165 Base DMG**.
  - Hệ số `+Mult`: `War Drum` (3 Attack = `+0.60`) + `Glass Cannon` (`+0.60`) = **`×2.20`** → **363 DMG trong 1 cú `×`** (chỉ cần 1 cú `×` + 1 Finisher 352 DMG là vượt xa 560 HP của Trùm cuối Overlord Rex!).

### Build 5: "Địa Hình Sống & Mỏ Vàng Vô Tận" — Living Board Terrain *(Tower 1.0 & Tower 2.0)*
- **Thứ tự Slot:**
  1. **Slot #1:** `Oracle Compass` (`BountyHunter` — gấp đôi Ô Vàng thành **40 Xu/ô** + auto-hint mọi lượt!)
  2. **Slot #2:** `Fate Dice` *(+3 Ô Vàng gần tâm)*
  3. **Slot #3:** `Cartographer's Eye` *(+3 Ô Vàng theo số Terrain)*
  4. **Slot #4:** `Siege Ram` *(hoặc `Torus Ring` / `Encircle Ring` ở T2 — kích hoạt **Terrain 3/3 Living Board**!)*
- **Sức mạnh:** Đầu mỗi trận bàn cờ mọc tới **8 Ô Vàng quanh tâm** (`3 FateDice + 3 Cartographer + 2 Set`) × 40 Xu = **320 Xu tiềm năng mỗi tầng**, và mỗi ô ăn xong lại **tự mọc thêm Ô Vàng hoặc Ô Sấm Sét mới** nhờ `Living Board` → vừa dư tiền mua sạch Shop + Campfire Heal, vừa liên tục nhận thêm lượt từ Sấm Sét!
