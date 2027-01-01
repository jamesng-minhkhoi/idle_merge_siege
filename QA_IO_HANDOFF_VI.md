# Idle Merge Siege – QA07: kiểm thử POCO và sửa giao diện
Ngày 31/12/2026, bản QA riêng. Không chỉnh main.

## QA06 trên POCO F3
- Chơi thực tế L1–L12 qua APK .ioqa code206; tất cả vượt qua, L12 3 sao, 6/6 quân còn sống.
- L1 ghép lính, đưa lên bàn, kéo về dự bị rồi đặt lại; L3 Undo phục hồi lượt chiêu mộ; L8 Grove mở đúng; L11 Ember+Grove chọn đồng thời 2/2 và chiến thắng.
- Khởi động lại QA vẫn lưu kết quả L12. Bản tester gốc com.doclapsoftware.idlemergesiege code2 v1.0 vẫn nguyên.
- Patch06 PC: 68 EditMode + 81 PlayMode PASS, 0 fail, 1 optional Film skip. Không suy ra tất cả 200 level đã được chơi trên POCO.
- QA09: giữ art pháo đài theo rule trong Result theo lựa chọn B của Hào; đồng bộ sân combat để Khôi xử lý sau.

## QA07 – 3 điểm sửa
1. Rail dự bị: khung không cắt ngang nhân vật có quân, giữ đáy/viền ngoài và cấp sao; ô trống giữ viền. Không thay đổi vị trí, hitbox, logic merge/return.
2. Tutorial: tọa độ chỉ trực tiếp tâm portrait unit; chỉnh pivot đúng đầu ngón tay, bob nhỏ; không thay đổi lời hướng dẫn hay bước chơi.
3. Scout: nền lưới đầy đủ 4×2, ô trống nhìn rõ. Hàng sau ở trên, hàng trước ở dưới; vị trí chính xác theo enemy slot, kể cả khoảng trống. Không tự dồn unit hay đổi formation. Sửa dùng asset có sẵn và không đổi art gameplay.

Tham khảo nguyên tắc bố trí đội hình từ các trang chính thức: Art of War: Legions (https://play.google.com/store/apps/details?id=com.addictive.strategy.army), Kingdom Clash (https://play.google.com/store/apps/details?id=azurgames.idle.war), Battle Legion (https://play.google.com/store/apps/details?id=com.traplight.battleslides). Đây là đề xuất UX của IO dựa trên cơ chế lựa chọn vị trí, không sao chép asset. GAME_DESIGN main c475223 đã kiểm tra: Scout/formation là một phần của flow; không có thay đổi gameplay.
  
## Trạng thái
- Unity runtime capture QA07 phiên bản đầu: 12 PNG, ba kích thước, Errors=False; xác nhận Scout và tutorial. Đã thêm polish viền lưới/rail nhỏ trước bản APK cuối.
- QA07 APK code207: đang build. Cần xác minh apk, cài cập nhật đúng QA package, chụp game thật trên POCO và regression. Đẩy nhánh chỉ sau khi Hào duyệt; không merge main.

## Kết quả QA07 đã xác minh
- APK code207: build thành công, 0 lỗi / 0 cảnh báo; 76.458.685 bytes, SHA256 6196D179B6BEDEAA139F5F007ABE2FA64EF2DA0DE4C5431193FA2076DB534C66. Package .ioqa, same debug signer, không quyền Internet.
- Cài cập nhật qua ADB thành công, giữ save; tester gốc v1.0 code2 không đổi.
- Thực tế POCO L19: Scout đủ 8 ô; con trỏ trúng portrait; hai quân vào dự bị (1/2, 2/2), không bị khung đè; trả cả hai về B1/B2, viền đầy đủ trở lại. Không đánh L19. L18 Hào chơi 2 sao sau cập nhật.
- Regression QA07_ScoutSlotsReserveRailAndTutorialPortrait PASS 1/1. Đã mở artifact 7 ảnh thật trên Chrome. Đang chờ Hào duyệt trước khi đưa source sang Mac mini và push nhánh riêng; KHÔNG merge vào main.
