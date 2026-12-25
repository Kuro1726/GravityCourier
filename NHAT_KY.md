# Nhật ký thí nghiệm AI làm game

| Ngày | Model | Yêu cầu | Kết quả | Mình phải can thiệp gì |
|---|---|---|---|---|
| 2026-12-15 | Sonnet 5.5 | Dựng bản chơi được đầu tiên từ ý tưởng | Chơi thử: điều khiển ổn, game hơi đơn giản | |
| 2026-12-24 | Sonnet 5.6 | Thêm chiều sâu cho màn chơi | Thêm 3 bưu kiện mỗi màn (chơi thử: độ khó vừa) | |
| 2026-12-24 | Opus 5.6 | Làm lại đồ hoạ màn 1 (được tự chọn phong cách) | Bỏ cách tính từng điểm ảnh trong C#; vẽ SVG bằng `art/build.py` rồi xuất PNG. Phong cách "Trung thu trong vũ trụ": bưu tá đi xe máy bay, phố nhỏ và làng quê trên hành tinh, trăng có chú Cuội. Hành tinh màn 1 to hơn, tỉ lệ thắng 3,8% → 5,9% | Mình chê bản Sonnet xấu, đổi model |
| 2026-12-24 | Opus 5.6 | Đưa màn 2, 3 sang cùng phong cách | Màn 2 làng chài đêm trăng, màn 3 hoàng hôn vùng cao; hành tinh chắn đường có mặt, bị đâm thì tỉnh dậy cáu. Bỏ hẳn đồ hoạ cũ (`Art.cs`). Tỉ lệ thắng 5,9% / 2,5% / 3,1% | |
| 2026-12-24 | Opus 5.6 | Thêm âm thanh | Tự tổng hợp bằng `art/sound.py`: 3 bản nhạc ngũ cung (đàn tranh, sáo, t'rưng) và 11 hiệu ứng; nút tắt nhạc / tắt hiệu ứng ở menu và bảng tạm dừng. AI không nghe được, chỉ đo âm lượng và điểm lặp | |
