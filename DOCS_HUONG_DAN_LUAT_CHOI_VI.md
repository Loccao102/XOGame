# TÀI LIỆU MÔ TẢ CHỨC NĂNG & HƯỚNG DẪN KIỂM THỬ (DÀNH CHO TESTER / QA)
**Tên dự án:** Gomoku Tower (Cờ Caro Chiến Thuật & Leo Tháp Roguelike)  
**Đối tượng sử dụng tài liệu:** Tester / QA / Vận hành  
**Mục đích:** Mô tả đầy đủ từng màn hình, từng nút bấm, luồng điều hướng từ chức năng này sang chức năng khác, các mục dữ liệu liên quan nhau và kịch bản kiểm thử chi tiết để Tester không phải tự dò tìm.

---

## PHẦN I. SƠ ĐỒ TỔNG QUAN CÁC MODULE & LUỒNG ĐIỀU HƯỚNG

Khi mở game, người chơi luôn bắt đầu tại **Màn Hình Chính (Lobby)**. Từ đây có thể đi tới toàn bộ **8 Module** của game theo bảng điều hướng dưới đây:

| STT | Khu vực / Nút bấm tại Màn hình chính | Mở ra Module / Màn hình nào? | Các mục liên quan bị ảnh hưởng |
| :---: | :--- | :--- | :--- |
| **1** | **Thanh Header trên cùng** (Xu `+`, Chuỗi thắng, Rương `0/3`, Nút `?`, Nút Loa) | Hộp nhận Xu thưởng, Mở Rương chiến thắng, Bảng Hướng dẫn (`How to play`), Bật/Tắt âm thanh | Hiển thị xuyên suốt ở cả Màn hình chính và Màn hình trận đấu. Tự động cập nhật ngay khi người chơi nhận thưởng hoặc tiêu Xu. |
| **2** | **Nút lớn `Play` (Màu xanh lá)** | Vào thẳng **Màn hình Trận đấu (Battle)** theo chế độ và luật đang chọn ở dòng chữ phụ bên dưới nút `Play` | Phụ thuộc vào lựa chọn hiện tại ở bảng **Choose your rules** và đối thủ đang chọn ở bảng **Change rival**. |
| **3** | **Nút `Change rules` (Màu xám đậm)** | Mở bảng **Choose your rules** (Chọn chế độ chơi & Luật bàn cờ / Chọn màn Giải đố) | Khi bấm `Start match` / `Start Stage X` sẽ đổi dòng mô tả dưới nút `Play` ngoài Lobby và vào trận mới theo đúng luật vừa chọn. |
| **4** | **Nút `Change rival` hoặc Ô `Rivals` (Màu cam)** | Mở bảng **Rivals & Rank** (Gồm 2 tab: **Top 10 Rivals** và **Achievements**) | Chọn đối thủ AI để thách đấu (đổi tên đối thủ dưới nút `Play`), xem thứ hạng ELO của người chơi và nhận thưởng **8 Thành tựu**. |
| **5** | **Dải `Daily mission` (Nhiệm vụ hàng ngày)** | Hiển thị nhiệm vụ hiện tại và mức thưởng (`+25` đến `+40` Xu) | Tự động kiểm tra khi kết thúc ván thắng; nếu đạt điều kiện sẽ cộng Xu ngay ở bảng Kết quả trận đấu và chuyển sang nhiệm vụ kế tiếp. |
| **6** | **Ô `Tower` (Màu tím)** | Mở bảng **Tower of Champions** (Chế độ Leo Tháp 15 tầng & Cửa hàng Cổ vật **Relic Shop**) | Liên kết trực tiếp với **Relic Shop (Caravan)**, thanh **4 ô Relic trong trận**, **Số Tim (Hearts)** và dòng trạng thái `Tower run` ở cuối màn hình chính. |
| **7** | **Ô `Shop` (Màu xanh dương)** | Mở bảng **Shop** (Gồm 3 tab: **Themes**, **Skins**, **Skills**) | Trừ Xu trên thanh Header; đổi giao diện bàn cờ (**Themes**), đổi hình dáng quân X/O (**Skins**) ở cả bàn cờ Demo ngoài Lobby lẫn bàn cờ trong trận; cộng số lượng kỹ năng (**Skills**) trong trận. |
| **8** | **Ô `Spin` (Màu vàng, có chấm đỏ)** | Mở bảng **Daily rewards & spin** (Điểm danh 7 ngày liên tiếp & Vòng quay may mắn) | Cộng Xu và vật phẩm kỹ năng (*Hint, Undo, Bomb, Freeze, Swap*); tự động tắt chấm đỏ ngoài Lobby sau khi đã nhận quà ngày hôm đó và đã dùng lượt quay miễn phí. |

---

## PHẦN II. MÔ TẢ CHI TIẾT TỪNG MODULE & CÁC MỤC LIÊN QUAN

### MODULE 1: Thanh Header Trên Cùng & Bảng Hướng Dẫn (`How to play`)
Thanh này luôn nằm cố định ở mép trên màn hình để người chơi theo dõi tài nguyên:
1. **Ô Xu (`CoinChip` — góc trên bên trái, có dấu `+` màu xanh)**:
   - Hiển thị tổng số Xu hiện có (mặc định khi mới vào game là **150 Xu**).
   - **Thao tác:** Bấm vào ô Xu sẽ mở hộp nhận **+25 Xu miễn phí** (sau 2 giây đếm ngược).
   - **Liên kết:** Mọi hoạt động thắng trận, làm nhiệm vụ, mở rương, bán Relic, điểm danh, quay thưởng hoặc mua sắm trong Shop đều cộng/trừ trực tiếp vào con số này.
2. **Ô Chuỗi Thắng (`0 streak` — biểu tượng ngọn lửa)**:
   - Tăng thêm `+1` mỗi khi người chơi thắng một ván bất kỳ.
   - **Liên kết:** Từ chuỗi **3 trận thắng liên tiếp trở lên**, mỗi trận thắng được cộng **+2 Sao xếp hạng** (thay vì +1 Sao). Nếu thua trận (ở chế độ thường), chuỗi thắng về 0 nhưng có thể khôi phục bằng nút **Rank Shield** ở bảng Kết quả thua.
3. **Ô Rương Chiến Thắng (`0/3` — góc phải)**:
   - Mỗi trận thắng tăng tiến độ rương thêm `1/3` → `2/3` → khi đủ `3/3` sẽ đổi màu vàng và hiện chữ **`Open!`**.
   - **Thao tác:** Khi chưa đủ `3/3`, bấm vào sẽ hiện thông báo cần thắng thêm mấy trận nữa. Khi đã hiện **`Open!`**, bấm vào sẽ nổ hiệu ứng nhận thưởng ngẫu nhiên (**Xu + Vật phẩm kỹ năng**) và quay lại `0/3`.
4. **Nút `?` (Bảng Hướng Dẫn — `How to play`)**:
   - **Thao tác:** Bấm vào mở bảng hướng dẫn gồm **3 tab**:
     - **Tab 1 (`Board rules`)**: Giải thích 7 luật bàn cờ và 5 loại ô đặc biệt.
     - **Tab 2 (`Tower & bosses`)**: Giải thích luật Leo Tháp 15 tầng, trang bị của Boss và Điềm báo (*Omens*).
     - **Tab 3 (`Relics & sets`)**: Giải thích cách mua/bán Relic và hiệu ứng khi ghép đủ bộ 3 Relic cùng hệ.
   - **Liên kết thông minh:** Nếu bấm nút `?` khi đang đánh ở chế độ **Tower**, bảng sẽ tự động mở sẵn ở **Tab 2 (`Tower & bosses`)**.
5. **Nút Loa (`SoundButton`)**:
   - Bấm để Bật / Tắt toàn bộ nhạc nền và âm thanh hiệu ứng (biểu tượng loa đổi trạng thái ngay lập tức). Ngoài ra, khi chuyển sang tab trình duyệt khác hoặc thu nhỏ cửa sổ, game tự động tắt tiếng.

---

### MODULE 2: Bảng Chọn Chế Độ & Luật Chơi (`Choose your rules`)
Mở ra khi bấm nút **`Change rules`** ngoài Lobby hoặc bấm vào **ô hiển thị cỡ bàn (`15×15 / Win 5`)** ở góc trên bên phải khi đang trong trận đấu.

#### A. Hàng chọn Chế độ (`Mode` — gồm 3 nút):
1. **`Vs AI` (Đấu với máy)**: Đấu với đối thủ AI đang được chọn. Hiển thị danh sách **7 luật bàn cờ** bên dưới.
2. **`2 players` (2 người chơi cùng máy)**: Hai người tự đánh X và O luân phiên trên cùng thiết bị. Hiển thị danh sách **7 luật bàn cờ** bên dưới.
3. **`Puzzles` (Giải đố thế cờ)**: Khi bấm sang tab này, danh sách 7 luật bàn cờ sẽ **tự động ẩn đi** và thay bằng giao diện chọn màn Giải đố:
   - **Chọn cỡ bàn giải đố (`Puzzle board size`)**: `Standard 15×15` hoặc `Compact 10×10`.
   - **Danh sách 6 màn thế cờ (`Stage 1` → `Stage 6`)**: Mỗi màn ghi rõ tên màn, gợi ý cách giải, giới hạn số nước đi tối đa (**3 đến 6 nước**) và tiền thưởng (**+70 Xu đến +120 Xu**). Nút bắt đầu ở dưới cùng tự đổi thành **`Start Stage X`**.

#### B. Chi tiết 7 Luật Bàn Cờ (Khi chọn `Vs AI` hoặc `2 players`):
| STT | Tên luật trên giao diện | Cỡ bàn | Điều kiện thắng & Cơ chế đặc biệt cần test |
| :---: | :--- | :---: | :--- |
| **1** | **Classic Caro 15×15** | 15×15 | Nối đủ **5 quân liên tiếp** (ngang, dọc, chéo) là thắng. Không có ô bẫy. |
| **2** | **Quick Caro 10×10** | 10×10 | Giống Classic nhưng bàn nhỏ 10×10, nối **5 quân liên tiếp** là thắng. |
| **3** | **Infinite 3×3 Bolt** | 3×3 | Nối **3 quân liên tiếp** là thắng. Mỗi bên chỉ được có tối đa **3 quân trên bàn**: khi đã có 3 quân, quân cũ nhất sẽ nhấp nháy; đặt **quân thứ 4** thì **quân thứ 1 tự biến mất**. |
| **4** | **Gravity Drop 8×8** | 8×8 | Luật thả rơi trọng lực: bấm vào bất kỳ ô nào trong cột, quân cờ sẽ **tự rơi xuống ô trống thấp nhất** của cột đó. Nối **4 quân liên tiếp** là thắng. |
| **5** | **Strict Caro 10×10** | 10×10 | Luật chặn 2 đầu: nếu tạo thành hàng **đúng 5 quân nhưng cả 2 đầu đều bị quân địch (hoặc mép bàn) chặn kín** thì **KHÔNG được tính là thắng** (hiện thông báo *STRICT BLOCK RULE*). Phải hở ít nhất 1 đầu mới thắng. |
| **6** | **Chaos Minefield & Portals** | 10×10 | Bàn cờ sinh ngẫu nhiên 5 loại ô đặc biệt: **Ô Vàng** (+20 Xu), **Ô Sét** (được đánh thêm 1 lượt ngay lập tức), **Mìn Ẩn** (đạp vào nổ tung các quân xung quanh), **Cổng Dịch Chuyển** (đặt vào cổng 1 tự nhân bản thêm 1 quân ở cổng 2), **Đá Chắn** (không đặt quân vào được). |
| **7** | **Gobblet Stack 4×4** | 4×4 | Quân cờ có 3 kích cỡ (**Lv.1, Lv.2, Lv.3**). Ngoài việc đánh vào ô trống, người chơi được phép **đặt đè lên quân đối phương nhỏ hơn** để nuốt quân đó và nâng cấp quân mình lên cỡ lớn hơn (mỗi bên có tối đa 2 lần đè quân/trận). Nối **4 quân liên tiếp** là thắng. |

---

### MODULE 3: Màn Hình Trận Đấu (`Battle`) & 6 Nút Kỹ Năng
Khi bấm `Play` hoặc `Start match`, người chơi vào màn hình trận đấu:
1. **Thanh thông tin phía trên bàn cờ**:
   - **Nút Ngôi Nhà (Góc trái)**: Quay về Màn hình chính (Lobby).
   - **Thẻ người chơi `You (X)` và Thẻ đối thủ `(O)`**: Bên nào đang tới lượt sẽ sáng màu nền.
   - **Nút Cỡ bàn (`15×15 / Win 5` — Góc phải)**: Bấm vào mở nhanh bảng đổi luật.
   - **Thanh Lượt đi & Đồng hồ đếm ngược**: Có thanh thời gian màu xanh chạy lùi (30 giây/lượt; chuyển sang màu đỏ khi sắp hết giờ; tự động tạm dừng khi mở bất kỳ hộp thoại nào).
2. **6 Nút Kỹ Năng Chiến Thuật (Ở dưới bàn cờ)**:
   - Mỗi nút có vòng tròn nhỏ ở góc phải hiển thị **số lượng còn lại trong kho** (ví dụ `2`). Nếu số lượng về `0`, nhãn sẽ đổi thành **`AD`** (bấm vào xem hộp thưởng 2 giây để nhận thêm lượt dùng ngay trong trận):
   - **Hint (Bóng đèn vàng)**: Tô sáng màu xanh lá ở ô nước đi tốt nhất trên bàn cờ.
   - **Undo (Mũi tên quay lui xanh dương)**: Lùi lại 1 lượt đi (cả nước của AI và nước của người chơi), khôi phục nguyên trạng bàn cờ trước nước đi đó.
   - **Bomb (Quả bom đỏ)**: Bấm nút Bomb → thanh trạng thái báo chọn mục tiêu → bấm vào **1 quân của đối phương** trên bàn để phá hủy quân đó. (Nếu bấm lại nút Bomb lần nữa sẽ hủy chế độ ngắm).
   - **Freeze (Bông tuyết xanh nhạt)**: Bấm nút Freeze → bấm vào **1 ô trống** trên bàn để đóng băng ô đó trong **3 lượt** (trên ô hiện số đếm ngược `3` → `2` → `1`).
   - **Swap (Mũi tên xoay tím)**: Bấm nút Swap → bấm vào **1 quân của đối phương** để đổi thẳng quân đó thành quân của mình.
   - **Reset (Mũi tên xanh lá)**: Chơi lại ván mới ngay lập tức.

---

### MODULE 4: Kết Quả Trận Đấu, Hồi Sinh (`Second Chance`) & Nhiệm Vụ Ngày
1. **Hộp thoại Hồi Sinh (`Second chance!` — chỉ hiện khi thua AI ở chế độ thường hoặc hết nước đi ở chế độ Puzzle)**:
   - Khi AI vừa đánh nước thắng (hoặc người chơi hết số nước ở màn Puzzle), trước khi xử thua hẳn, game hiện bảng **Second chance!**:
   - Bấm **`Watch ad: revive`**: Hệ thống tự động **xóa nước vừa thắng của AI**, đóng băng ô đó lại (hoặc cộng thêm **+3 nước đi** nếu đang chơi Puzzle) để người chơi đánh tiếp!
   - Bấm **`No thanks`**: Chuyển sang bảng Kết quả Thua.
2. **Bảng Kết Quả Trận Đấu (Thắng / Thua / Hòa)**:
   - **Khi Thắng**: Cộng Xu thưởng ván đấu, cộng Sao xếp hạng, tăng Chuỗi thắng, tăng tiến độ Rương `0/3`, kiểm tra hoàn thành **Nhiệm vụ hàng ngày (`Daily mission`)**. Có nút **`Watch ad: 2× coins`** để nhân đôi số Xu vừa nhận.
   - **Khi Thua (Chế độ thường)**: Trừ 1 Sao xếp hạng và mất Chuỗi thắng, nhưng có nút **`Watch ad: rank shield`** để lấy lại ngay Sao và Chuỗi thắng vừa mất.

---

### MODULE 5: Cửa Hàng Giao Diện & Vật Phẩm (`Shop` — 3 Tab)
Mở từ ô **`Shop`** ngoài màn hình chính. Có 3 tab rõ ràng:
1. **Tab `Themes` (Đổi màu bàn cờ & phông nền — 4 chủ đề)**:
   - *Pastel Clay* (Mặc định), *Notebook Grid* (100 Xu), *Royal Wood* (150 Xu), *Pastel Candy* (200 Xu).
   - Có thể mở khóa bằng **Xu** hoặc bấm nút **Thử nghiệm miễn phí**. Khi bấm **`Equip`**, toàn bộ màu nền, khung bàn cờ ngoài Lobby và trong trận đổi màu ngay lập tức.
2. **Tab `Skins` (Đổi hình dáng quân cờ X/O — 5 bộ)**:
   - *Neon X vs O* (Mặc định), *Blaze vs Frost* (100 Xu), *Blade vs Aegis* (150 Xu), *Crown vs Ruby* (200 Xu — hoặc tự động mở khóa miễn phí khi vượt qua Tầng 10 chế độ Tower), *Nova vs Lunar* (250 Xu).
3. **Tab `Skills` (Mua thêm lượt kỹ năng)**:
   - Cho phép dùng Xu (hoặc nhận thưởng) để nạp thêm số lượng *Hint, Undo, Bomb, Freeze, Swap* vào kho dự trữ.

---

### MODULE 6: Đối Thủ & Thành Tựu (`Rivals` — 2 Tab)
Mở từ nút **`Change rival`** hoặc ô **`Rivals`** ngoài Lobby:
1. **Tab `Top 10 Rivals` (Bảng xếp hạng ELO & Chọn đối thủ AI)**:
   - Hiển thị vị trí hiện tại của người chơi (`YOU (Player)`) so với các AI từ 550 ELO đến 1900 ELO.
   - Các đối thủ AI có nút **`Challenge`**: Bấm vào sẽ chọn đối thủ đó và **vào thẳng trận đấu với đối thủ đó** (các đối thủ từ *Frost Witch Lyra 1380 ELO* trở lên biết tự tung kỹ năng đóng băng ô cờ của người chơi trong trận!).
2. **Tab `Achievements` (8 Mốc Thành Tựu)**:
   - Hiển thị tiến độ thực tế (ví dụ `1/3`, `5/5`). Khi đủ điều kiện, nút chuyển sang màu xanh **`Claim`** — bấm vào nhận **30 đến 100 Xu** kèm vật phẩm kỹ năng.

---

### MODULE 7: Điểm Danh 7 Ngày & Vòng Quay May Mắn (`Spin`)
Mở từ ô **`Spin`** ngoài Lobby (có **chấm đỏ** ở góc trên bên phải ô `Spin` khi có quà chưa nhận):
1. **Khung trên — Chuỗi Điểm Danh 7 Ngày (`7-Day Login Streak`)**:
   - Gồm 7 ô từ **Day 1** đến **Day 7** (Ngày 1: +25 Xu → Ngày 2: +15 Xu & +1 Hint → Ngày 3: +40 Xu → Ngày 4: +20 Xu & +2 Undo → Ngày 5: +60 Xu → Ngày 6: +25 Xu & +1 Bomb → Ngày 7: +120 Xu & +1 toàn bộ kỹ năng).
   - Mỗi ngày mở game được bấm nút **`Claim Day X Gift`** (hoặc bấm trực tiếp vào ô ngày đang sáng màu vàng) **1 lần**. Sau khi nhận, ô đó đổi sang màu xanh lá **`Claimed ✓`** và khóa nút đến ngày hôm sau.
2. **Khung dưới — Vòng Quay May Mắn (`Lucky Prize Wheel`)**:
   - Có 1 lượt **`Spin now (free)`** miễn phí. Bấm quay sẽ chạy hiệu ứng đèn nhảy qua 6 ô phần thưởng rồi trao Xu / Kỹ năng trúng thưởng. Sau khi hết lượt miễn phí có thể bấm quay thưởng thêm.

---

### MODULE 8: Chế Độ Leo Tháp 15 Tầng (`Tower of Champions`) & Cửa Hàng Cổ Vật (`Relic Shop`)
Đây là chế độ lớn và sâu nhất của game. Mở từ ô **`Tower`** ngoài Lobby:

#### A. Luồng chơi từ Tầng 1 đến Tầng 15:
1. **Màn hình danh sách 15 Tầng (`Tower of Champions`)**:
   - Hiển thị thông tin lượt chạy hiện tại ở đầu bảng: `Seed #... · Floor X/15 · Hearts 1/1 · Relics X/4`.
   - Danh sách 15 tầng từ **F1** đến **F15**: chỉ tầng hiện tại có nút xanh **`Battle`** để vào đánh (các tầng đã qua hiện `Cleared`, các tầng trên hiện `Locked`).
   - Nút **`New run`** (Góc dưới trái): Tạo lại lượt leo tháp mới từ Tầng 1 với mã Seed ngẫu nhiên mới.
   - Nút **`Relic shop`** (Góc dưới phải): Mở cửa hàng mua/bán Cổ vật trước khi vào trận.
2. **Quy tắc trong trận đấu Tháp (`Tower Battle`)**:
   - **Giới hạn Tay cờ (`Hands left`)**: Trên thanh lượt đi ghi rõ số tay cờ còn lại (ví dụ `Floor 2 · 30 hands left`). Mỗi lần người chơi đặt 1 quân X sẽ giảm 1 tay cờ. **Nếu về 0 tay cờ mà chưa thắng Boss, người chơi bị xử thua tầng đó!**
   - **Khay 4 ô Relic trong trận**: Nằm ngay phía trên cụm 6 nút kỹ năng. Hiển thị tối đa 4 Relic đang đeo kèm trạng thái trực tiếp:
     - **`(USED)`**: Relic chỉ kích hoạt 1 lần mỗi trận và đã dùng xong ở tầng này (sang tầng sau sẽ hồi lại).
     - **`(OFF)`**: Relic bị khóa ở tầng 9 hoặc 14 do dị biến *The Arm* của Boss.
     - **`(X/2)`**: Số lượt Undo miễn phí còn lại của *Chrono Pocket*.
     - **`(+X)`**: Số tay cờ cộng thêm tích lũy của *Ember Brand*.
     - **`(X/4)`**: Đếm số nước đi của *Alchemist Core* (đủ 4/4 cộng +10 Xu).
   - **Thao tác kiểm tra Relic trong trận:** Bấm vào bất kỳ ô Relic nào sẽ hiện thẻ thông tin chi tiết của Relic đó.
3. **Luồng sau khi Thắng một tầng Tháp**:
   - Bảng Kết quả thắng hiện nút **`Open relic shop`** → bấm vào mở **Relic Shop**.
   - Ở đầu bảng **Relic Shop** có dòng chữ màu cam báo trước thông tin **Tầng kế tiếp** (`Next: floor X · Tên Boss · Luật Blind · Số tay cờ`) để người chơi biết sắp gặp Boss gì mà mua Relic khắc chế.
   - Khi đóng **Relic Shop** (bằng nút **`Next floor`**, nút **`×`** hoặc bấm ra vùng nền tối bên ngoài), game sẽ **tự động chuyển thẳng vào trận đấu của tầng tiếp theo**.
4. **Thao tác Mua, Xem chi tiết & Kéo-Thả để Bán Relic trong `Relic Shop`**:
   - **Mua Relic:** Bấm nút giá tiền (có icon đồng xu màu xanh lá) ở bên phải mỗi hàng Relic. (Tối đa đeo 4 Relic; nếu có *Haggler's Tag* giá tự giảm 20%).
   - **Xem chi tiết Relic:** Bấm trực tiếp vào phần tên/mô tả của hàng Relic trên kệ hoặc bấm vào ô Relic đang đeo ở khay dưới.
   - **Bán Relic (2 cách):**
     - **Cách 1 (Kéo thả):** Nhấn giữ chuột/ngón tay vào một ô Relic đang đeo ở khay dưới, kéo lên vùng màu cam **`Drag here to sell`** (hoặc kéo ra ngoài khay) rồi thả ra → hoàn lại 50% Xu.
     - **Cách 2 (Bấm nút trong thẻ thông tin):** Bấm vào ô Relic đang đeo → trong thẻ thông tin hiện ra, bấm nút màu đỏ **`Sell (+XXc)`**.
   - **Ghép Bộ 3 Relic Cùng Hệ (`Set Bonus`)**:
     - Mỗi Relic thuộc 1 trong 4 hệ: **Attack** (Tấn công), **Defence** (Phòng thủ), **Economy** (Kinh tế), **Terrain** (Địa hình).
     - Khi đeo được `2/3` món cùng hệ, tiêu đề khay trang bị sẽ báo màu vàng `2/3`; khi đeo đủ **`3/3` món cùng hệ**, tiêu đề báo màu xanh lá **`Set ACTIVE`** và kích hoạt thưởng bộ!

---

## PHẦN III. CHECKLIST KIỂM THỬ NHANH CHO TESTER (QA TEST CASES)

| Mã TC | Hạng mục kiểm tra | Các bước thực hiện (Steps) | Kết quả mong đợi (Expected Result) |
| :---: | :--- | :--- | :--- |
| **TC-01** | Đóng hộp thoại bằng cách bấm ra ngoài | Mở lần lượt các bảng: *Choose your rules, Tower, Shop, Rivals, Spin, How to play* rồi bấm chuột vào vùng nền tối bên ngoài bảng | Tất cả các bảng đều đóng lại mượt mà; riêng bấm vào bên trong bảng thì không bị đóng nhầm. |
| **TC-02** | Chọn chế độ Giải đố (`Puzzles`) | Bấm `Change rules` → Chọn tab `Puzzles` → Chọn `Compact 10×10` → Chọn `Stage 2: Counter Strike` → Bấm `Start Stage 2` | Khi bấm tab `Puzzles`, 7 luật cờ thường ẩn đi, hiện chọn cỡ bàn 15×15 / 10×10 và 6 màn Puzzle. Vào trận đúng bàn 10×10 với các quân cờ xếp sẵn của Stage 2. |
| **TC-03** | Kiểm tra luật `Infinite 3×3 Bolt` | Bấm `Change rules` → Chọn `2 players` → Chọn `Infinite 3×3 Bolt` → `Start match` → Đánh lần lượt 4 quân X (xen kẽ 3 quân O) | Khi đặt quân X thứ 3, quân X thứ 1 nhấp nháy. Ngay khi đặt quân X thứ 4, quân X thứ 1 biến mất khỏi bàn cờ. |
| **TC-04** | Kiểm tra luật `Strict Caro` (Chặn 2 đầu) | Chọn `2 players` → `Strict Caro 10×10` → Cho O chặn sẵn 2 đầu ở `(5,2)` và `(5,8)`, sau đó đánh 5 quân X liên tiếp từ `(5,3)` đến `(5,7)` | Không xử thắng cho X, hiện thông báo *STRICT BLOCK RULE! 5-in-a-row blocked on both ends does NOT win!* |
| **TC-05** | Kiểm tra Điểm danh 7 ngày & Vòng quay | Ngoài Lobby bấm vào ô `Spin` → Bấm `Claim Day 1 Gift` → Bấm `Spin now (free)` → Đóng bảng ra ngoài Lobby | Nhận đủ +25 Xu của Ngày 1 (ô Day 1 chuyển sang `Claimed ✓`), quay thưởng nhận quà, và chấm đỏ trên ô `Spin` ngoài Lobby biến mất. |
| **TC-06** | Mua, Xem & Kéo thả bán Relic trong Tower | Mở `Tower` → Bấm `Relic shop` → Mua 1 Relic → Bấm vào ô Relic vừa mua ở khay dưới để xem popup → Đóng popup rồi nhấn giữ kéo ô Relic đó ra ngoài khay | Relic vào ô `Slot 1`; bấm vào hiện bảng chi tiết kèm hệ *Archetype*; kéo ra ngoài hiện thanh *Sell* và bán thành công hoàn lại 50% Xu. |
| **TC-07** | Luồng qua tầng trong Tower | Thắng Tầng 1 trong `Tower` → Bấm `Open relic shop` ở bảng thắng → Xem dòng chữ cam báo trước Boss tầng 2 → Bấm nút `×` (hoặc `Next floor`) | Đóng Relic Shop sẽ tự động bắt đầu ngay trận đấu của **Tầng 2**, không bị kẹt lại ở bàn cờ Tầng 1 đã kết thúc. |
| **TC-08** | Kiểm tra lưu dữ liệu khi tải lại trang (F5) | Mua 1 Theme hoặc nhận quà Điểm danh / thắng 1 trận → Bấm **F5 (Reload)** trình duyệt | Toàn bộ số Xu, Theme đã mở khóa, tầng Tower đang đi và trạng thái đã nhận quà Điểm danh trong ngày được giữ nguyên. |

| **TC-09** | Kiểm tra Relic phá đá (*Siege Ram*) & phá băng (*Thaw Charm*) | Đeo *Siege Ram* vào tầng có Đá chắn (Tầng 4) → bấm đánh đè lên viên đá. Đeo *Thaw Charm* vào tầng Boss đóng băng (Tầng 3) → bấm đánh vào ô vừa bị Boss đóng băng | Với *Siege Ram*: đặt quân X đè vỡ tảng đá (mỗi trận 1 lần, sau đó nhãn Relic hiện `(USED)`). Với *Thaw Charm*: ô băng của Boss chỉ khóa Boss, người chơi vẫn đặt quân X vào được. |
| **TC-10** | Kiểm tra Hồi sinh (*Second chance!*) | Đánh thua AI ở chế độ *Vs AI* (hoặc hết nước ở *Puzzles*) → Khi hiện bảng *Second chance!*, bấm `Watch ad: revive` | Quân vừa thắng của AI bị xóa khỏi bàn và ô đó bị đóng băng (hoặc được cộng thêm +3 nước đi ở chế độ *Puzzles*), trận đấu tiếp tục. |

---

## PHẦN IV. PHỤ LỤC TRA CỨU NHANH 15 TẦNG THÁP & 30 RELIC CHO TESTER

### 1. Bảng Tra Cứu 15 Tầng Tháp (`Tower of Champions`)

| Tầng | Tên Boss trên màn hình | Điểm ELO | Cỡ bàn & Luật đặc biệt của tầng | Trang bị của Boss | Số tay cờ tối đa | Thưởng gốc |
| :---: | :--- | :---: | :--- | :--- | :---: | :---: |
| **Tầng 1** | **Scout Pip** | 650 | Bàn 10×10 — Cờ Caro 5 nước cơ bản | Không có | 30 tay cờ | 20 Xu |
| **Tầng 2** | **Sentinel Jax** | 800 | Bàn 15×15 — Cờ Caro 5 nước tiêu chuẩn | Không có | 30 tay cờ | 25 Xu |
| **Tầng 3** | **Warden Frost** | 950 | Bàn 15×15 (*The Hook*) — Boss đóng băng ô tấn công sau khi đánh | **Frost Staff** (Đóng băng 2 nhịp) | 30 tay cờ | 35 Xu |
| **Tầng 4** | **Valkyrie Freya** | 1050 | Bàn 15×15 (*The Wall*) — Có **8 tảng đá chắn** trên bàn | **Mirror Aegis** (Miễn nhiễm Bomb & Swap) | 30 tay cờ | 45 Xu |
| **Tầng 5** | **Shadow Kael** | 1150 | Bàn 15×15 (*Strict Caro*) — Chặn 2 đầu không được tính thắng | **Thorn Armor** (Phản đòn đóng băng) | 30 tay cờ | 60 Xu |
| **Tầng 6** | **Corsair Vance** | 1250 | Bàn 8×8 (*Gravity Drop*) — Cờ thả rơi trọng lực (Thắng 4) | **Flame Blade** (Phá hủy 1 quân X) | 80 tay cờ | 70 Xu |
| **Tầng 7** | **Archmage Lyra** | 1350 | Bàn 4×4 (*Gobblet Stack*) — Quân lớn đè quân bé 3 kích cỡ (Thắng 4) | **Frost Staff** (Đóng băng 2 nhịp) | 30 tay cờ | 85 Xu |
| **Tầng 8** | **Twin-Fang Ken** | 1450 | Bàn 15×15 (*Twin Dragon*) — Phải tạo **2 đường 5 riêng biệt** mới thắng | **Thunder Hammer** (Đánh đúp 2 nước) | 35 tay cờ | 100 Xu |
| **Tầng 9** | **Inquisitor Vane** | 1550 | Bàn 15×15 (*The Arm*) — **Khóa ngẫu nhiên 1 Relic** của người chơi + Luật chặn 2 đầu | **Mirror Aegis** (Miễn nhiễm Bomb & Swap) | 30 tay cờ | 115 Xu |
| **Tầng 10** | **Void Weaver** | 1700 | Bàn 15×15 (*The Void*) — **Khóa 9 ô 3×3 chính giữa bàn** + Phải tạo **2 đường 5** (Thắng tầng 10 mở khóa Skin *Crown vs Ruby*) | **Omni Crown** (Đóng băng + Đánh đúp) | 38 tay cờ | 135 Xu |
| **Tầng 11** | **Runesmith Tor** | 1820 | Bàn 15×15 (*Collapsing Arena*) — Vòng ngoài bàn cờ **sụp đổ thành đá** ở nước thứ 18 | **Flame Blade** (Phá hủy 1 quân X) | 32 tay cờ | 150 Xu |
| **Tầng 12** | **Tempest Zeph** | 1940 | Bàn 8×8 (*Gravity Storm*) — Trọng lực 8×8 kèm bão sét xuất hiện ở nước thứ 16 | **Thunder Hammer** (Đánh đúp 2 nước) | 70 tay cờ | 170 Xu |
| **Tầng 13** | **Dread Lord Mal** | 2060 | Bàn 15×15 (*Chaos Minefield*) — Bãi mìn & cổng dịch chuyển + Phải tạo **2 đường 5** | **Thorn Armor** (Phản đòn đóng băng) | 38 tay cờ | 190 Xu |
| **Tầng 14** | **Chronos Prime** | 2200 | Bàn 15×15 (*Mid-Match Shift*) — Đổi sang luật chặn 2 đầu giữa trận + Khóa 1 Relic | **Mirror Aegis** (Miễn nhiễm Bomb & Swap) | 34 tay cờ | 220 Xu |
| **Tầng 15** | **Grandmaster Zero** | 2400 | Bàn 15×15 (*Overlord Apex*) — Hố đen 3×3 giữa bàn + Vòng ngoài sụp đổ mỗi 10 nước + Phải tạo **2 đường 5** | **Omni Crown** (Đóng băng + Đánh đúp) | 42 tay cờ | 300 Xu |

---

### 2. Bảng Tra Cứu 30 Cổ Vật (`Relics`) & Thưởng Bộ 3 Món (`Set Bonus`)

- **Quy tắc chung:** Người chơi đeo tối đa **4 Relic**. Khi đeo đủ **3 Relic thuộc cùng 1 Hệ**, hiệu ứng **Set Bonus** của hệ đó sẽ tự động bật sáng (`Set ACTIVE`).
- **Giới hạn cộng dồn lượt đi thêm:** Tất cả các Relic cho lượt đi thêm (*Twin Threat, Counterstrike, Opening Gambit, Glass Cannon*) dùng chung mức trần tối đa **2 lượt đi thêm mỗi trận**.

#### Nhóm 1: Hệ Tấn Công (`Attack` — Đủ 3 món: **+4 tay cờ mỗi tầng**)
| STT | Tên Relic trên màn hình | Độ hiếm & Giá gốc | Tác dụng cần kiểm tra trong trận |
| :---: | :--- | :---: | :--- |
| **1** | **Twin Threat** | Rare · 45 Xu | Mỗi trận 1 lần: khi đặt quân tạo đường **3 thoáng 2 đầu**, nhận ngay **+1 lượt đi thêm** và **+15 Xu**. |
| **2** | **Counterstrike** | Rare · 45 Xu | Mỗi trận 1 lần: khi đặt quân **chặn đứng đường 4 (hoặc nước đôi)** của Boss, nhận **+1 lượt đi thêm** và **+15 Xu**. |
| **3** | **Opening Gambit** | Uncommon · 35 Xu | Mỗi trận 1 lần: ngay khi đặt **quân X thứ 3** của ván đấu, nhận **+1 lượt đi thêm**. |
| **4** | **Glass Cannon** | Rare · 50 Xu | Giảm **-8 tay cờ tối đa**, đổi lại cứ mỗi **quân X thứ 12** đặt xuống sẽ nhận **+1 lượt đi thêm**. |
| **5** | **Rune Breaker** | Rare · 50 Xu | Mỗi trận 1 lần: khi đặt quân X **sát cạnh 1 quân O của Boss**, tự động đập vỡ và xóa quân O đó khỏi bàn. |
| **6** | **Prism Lens** | Rare · 45 Xu | Đường **4 quân chéo thoáng cả 2 đầu** được tính là **Thắng ngay lập tức** (không cần nối tới quân thứ 5). |
| **7** | **Sand Hourglass** | Common · 30 Xu | Cộng thêm **+6 tay cờ** vào giới hạn tay cờ của mọi tầng. |
| **8** | **Second Wind** *(Dùng 1 lần)* | Uncommon · 35 Xu | Khi người chơi vừa hết sạch tay cờ, Relic này tự biến mất để cộng thêm **+10 tay cờ** cứu thua tại chỗ. |
| **9** | **War Drum** | Uncommon · 40 Xu | Cộng thêm **+2 tay cờ cho mỗi Relic hệ Attack** đang đeo trên người. |
| **10** | **Ember Brand** | Rare · 45 Xu | Cứ mỗi tầng thắng khi đang đeo sẽ tích lũy **+1 tay cờ vĩnh viễn** cho lượt chạy đó (tối đa **+8 tay cờ**; mất Tim sẽ về 0). |

#### Nhóm 2: Hệ Phòng Thủ (`Defence` — Đủ 3 món: **Giảm 100 ELO của mọi Boss**)
| STT | Tên Relic trên màn hình | Độ hiếm & Giá gốc | Tác dụng cần kiểm tra trong trận |
| :---: | :--- | :---: | :--- |
| **11** | **Aegis Mirror** | Uncommon · 35 Xu | Mỗi trận 1 lần: tự động **đóng băng ô thắng của Boss trong 2 lượt** ngay trước khi Boss kịp đánh vào đó. |
| **12** | **Phoenix Sigil** | Legendary · 65 Xu | Mỗi trận 1 lần: khi Boss vừa nối đủ 5 quân để thắng, tự động **đốt cháy quân vừa đánh của Boss**, khóa băng ô đó 2 lượt và trả lượt cho người chơi. |
| **13** | **Red Talisman** *(Dùng 1 lần)* | Legendary · 60 Xu | Khi Boss thắng, lá bùa tự hủy để **xóa sạch toàn bộ hàng 5 quân thắng của Boss**, đóng băng các ô đó 2 lượt và cứu thua. |
| **14** | **Crimson Ward** *(Dùng 1 lần)* | Rare · 50 Xu | Khi bị xử thua một tầng Tháp, lá chắn tự vỡ để **không bị mất Tim** và được đánh lại tầng đó. |
| **15** | **Thaw Charm** | Common · 25 Xu | Ô do Boss đóng băng **chỉ khóa mỗi mình Boss**, người chơi vẫn bấm đặt quân X vào ô băng đó được. |
| **16** | **Overlord Crown** | Legendary · 60 Xu | Thưởng thêm **+30 Xu** sau mỗi tầng thắng, đồng thời giúp kỹ năng *Bomb / Swap* xuyên qua khiên *Mirror Aegis* của Boss. |
| **17** | **Chrono Pocket** | Uncommon · 35 Xu | Cho **2 lượt Undo miễn phí** ở mỗi tầng Tháp (trên thẻ Relic hiện `2/2` → `1/2` → `(USED)`). |
| **18** | **Bulwark Idol** | Uncommon · 40 Xu | Giảm **-40 ELO của Boss cho mỗi Relic hệ Defence** đang đeo. |

#### Nhóm 3: Hệ Kinh Tế (`Economy` — Đủ 3 món: **+25% Xu thưởng qua tầng**)
| STT | Tên Relic trên màn hình | Độ hiếm & Giá gốc | Tác dụng cần kiểm tra trong trận |
| :---: | :--- | :---: | :--- |
| **19** | **Dragon Edge** | Common · 25 Xu | Đặt quân X cách một quân X khác theo **bước nhảy quân Mã (chữ L: 2×1 hoặc 1×2)** nhận ngay **+10 Xu**. |
| **20** | **Alchemist Core** | Common · 30 Xu | Cứ mỗi **4 quân X** đặt xuống bàn (`1/4` → `4/4`) sẽ biến ô đó thành Ô Vàng và cộng ngay **+10 Xu**. |
| **21** | **Oracle Compass** | Uncommon · 40 Xu | Tự động **tô sáng ô gợi ý tốt nhất ở đầu mỗi lượt đi**, đồng thời ăn Ô Vàng được **+40 Xu** (gấp đôi mức +20 Xu thường). |
| **22** | **Fortune Scroll** *(Dùng 1 lần)* | Uncommon · 30 Xu | Tự tiêu hao khi thắng tầng tiếp theo để **nhân ba (3×) số Xu thưởng của tầng đó**. |
| **23** | **Haggler's Tag** | Common · 25 Xu | Giảm giá **-20% mọi Relic** bày bán trong cửa hàng *Relic Shop*. |
| **24** | **Cursed Coin** | Rare · 35 Xu | Boss mạnh thêm **+150 ELO**, đổi lại tiền thưởng qua tầng tăng thêm **+50% Xu**. |
| **25** | **Merchant's Crown** | Uncommon · 40 Xu | Tăng **+10% Xu thưởng qua tầng cho mỗi Relic hệ Economy** đang đeo. |

#### Nhóm 4: Hệ Địa Hình (`Terrain` — Đủ 3 món: **+2 Ô Vàng xuất hiện đầu trận**)
| STT | Tên Relic trên màn hình | Độ hiếm & Giá gốc | Tác dụng cần kiểm tra trong trận |
| :---: | :--- | :---: | :--- |
| **26** | **Chaos Sapper** | Uncommon · 35 Xu | Gài thêm **3 quả Mìn Ẩn** trên bàn cờ khi bắt đầu mỗi tầng Tháp. |
| **27** | **Hawk Telescope** | Uncommon · 35 Xu | Làm **lộ diện toàn bộ Mìn Ẩn** trên bàn cờ ngay từ nước đi đầu tiên. |
| **28** | **Fate Dice** | Common · 25 Xu | Tạo thêm **3 Ô Vàng** gần khu vực trung tâm bàn cờ ở đầu mỗi trận. |
| **29** | **Siege Ram** | Common · 25 Xu | Mỗi trận 1 lần: cho phép người chơi **bấm đặt quân X đè thẳng lên một Ô Đá Chắn**, đập vỡ tảng đá đó. |
| **30** | **Cartographer's Eye** | Uncommon · 40 Xu | Tạo thêm **+1 Ô Vàng ở đầu trận cho mỗi Relic hệ Terrain** đang đeo. |
