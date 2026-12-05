# Phân tích yêu cầu — Phản hồi của bệnh viện về XML theo QĐ 3176 sửa đổi

| Mục | Nội dung |
|---|---|
| Nguồn | Google Sheet "Nội dung thay đổi" (tab gid 1116205594), cột **Phản hồi his** |
| Căn cứ | File chuẩn `261116_Chuan du lieu dau ra (sua 3176)_Final.xlsx` |
| Phạm vi | 6 dòng có phản hồi (9 chỉ tiêu): Check-in, XML1 (MA_LOAI_KCB), XML14 |
| Code đối chiếu | `common` Develop `84950d2`; bản vá viện HIS 2.416.0 (`_BanVa_XML3176_SuaDoi\2.416.0`) |
| Ngày | 04/12/2026 |

## 1. Tóm tắt

| # | Chỉ tiêu | Phản hồi của viện | Đánh giá | Loại việc | Hướng xử lý |
|---|---|---|---|---|---|
| 1 | Check-in `MA_THE_BHYT`, `GT_THE_TU`, `GT_THE_DEN` | Kiểm tra lại giới hạn ký tự, công ty đang trả lời là 12 ký tự | **Phản hồi đúng**. Câu trả lời "12 ký tự" của công ty sai. Code Check-in chưa ghi nhiều thẻ | Sửa thư viện (nhỏ) | Sửa câu trả lời trên sheet. Check-in ghi nhiều thẻ giống XML1 |
| 2 | `MA_LOAI_KCB` (Check-in, XML1) | Mã diện 06, 07 trên HIS không khớp QĐ 1804; bổ sung 07, sửa 06 | **Cần làm rõ**. Mã XML xuất ra vẫn khớp file chuẩn; lệch nằm ở danh mục diện điều trị | Dữ liệu danh mục | Không để viện tự thêm dòng mới. Lấy Phụ lục 01 QĐ 1804 để chốt |
| 3 | XML14 `SO_GIAYHEN_KL` | Số giấy hẹn đang theo định dạng "số/năm" | **Phản hồi đúng, cần quyết định nguồn số** | Nghiệp vụ + backend | Chốt số phiếu hẹn lấy từ đâu, định dạng nào |
| 4 | XML14 `NGAY_HEN_KL` | Màn hình chỉ nhập được 1 ngày hẹn nên chưa test được nhiều ngày | **Đúng hiện trạng**. HIS chỉ lưu 1 thời điểm hẹn | Thay đổi lớn (MOS + giao diện) | Tách thành giai đoạn sau. Hiện tại test ca 1 ngày hẹn |
| 5 | XML14 `MA_TTDV` | Chưa về NULL | **Chưa tái hiện được**. Code chế độ 3176 đã bỏ thẻ | Kiểm tra lại tại viện | Xin file XML, phiên bản và chế độ xuất |

## 2. Phân tích chi tiết

### 2.1. Check-in — MA_THE_BHYT, GT_THE_TU, GT_THE_DEN

**Quy định (file chuẩn, Bảng Check-in STT 8, 10, 11):**
- `MA_THE_BHYT`: kiểu chuỗi, kích thước **n**. Người bệnh có nhiều thẻ trong một đợt thì ghi đủ các thẻ, phân cách bằng `;`.
- `GT_THE_TU`, `GT_THE_DEN`: kích thước **n**. Mỗi giá trị **8 ký tự `yyyymmdd`**, nhiều thẻ thì phân cách bằng `;`.
- Không có chỗ nào quy định 12 ký tự. Định dạng 12 ký tự `yyyymmddHHMM` là của các trường thời điểm (`NGAY_VAO`, `NGAY_RA`, `NGAY_HEN_KL`…).

**Hiện trạng code:**
- XML1 đã ghi nhiều thẻ, nối bằng `;` (`Xml1Processor.cs`, dòng 127–161).
- Check-in chỉ lấy thẻ của lần đổi đối tượng hiện tại (`CheckInProcessor.cs:192–195`, `505–508`). Ngày thẻ đã đúng 8 ký tự.

**Đánh giá:**
- Viện phản hồi đúng: câu trả lời "12 ký tự" của công ty là sai, cần sửa lại trên sheet.
- Có một khoảng trống: Check-in chưa ghi nhiều thẻ. Ảnh hưởng thực tế thấp, vì Check-in gửi lúc tiếp đón, khi đó thường mới có 1 thẻ. Ca phát sinh là gửi lại Check-in sau khi đã đổi thẻ trong đợt.

**Đề xuất:**
- Sửa câu trả lời trên sheet: "`MA_THE_BHYT` 15 ký tự/thẻ; `GT_THE_TU`, `GT_THE_DEN` 8 ký tự `yyyymmdd`/thẻ; nhiều thẻ thì phân cách `;`; kích thước trường là n".
- Ở chế độ 3176, Check-in dùng chung logic gom thẻ của XML1, lấy các thẻ có hiệu lực tính đến thời điểm gửi. Có thể làm cùng việc còn tồn "Check-in ghi `MA_LOAI_KCB` / `MA_DOITUONG_KCB` nhiều mã".

### 2.2. MA_LOAI_KCB — mã diện 06, 07

**Hiện trạng code:** XML1 và Check-in sinh `MA_LOAI_KCB` theo **ID cố định** của diện điều trị (`Xml1Processor.cs:515–556`, `TreatmentTypeCodeResolver.cs`), không theo tên hay mã diện khai trong danh mục:

| Diện điều trị (ID cố định `IMSys.DbConfig`) | MA_LOAI_KCB |
|---|---|
| `ID__KHAM` | 01 |
| `ID__DTNGOAITRU` | 02 / 05 / 08 (theo bệnh mạn tính và dịch vụ) |
| `ID__DTNOITRU` | 03, hoặc 09 nếu nội trú dưới 4 giờ |
| `ID__DTBANNGAY` | 04 |
| `ID__TYTXA` | **06** |
| `ID__NHANTHUOC` | **07** |
| Diện khác | Lấy `TREATMENT_TYPE_CODE` nếu là 11–16, còn lại ghi **10** |

**Đối chiếu file chuẩn (bản 16/11/2026):** file vẫn mô tả 06 = "Điều trị lưu tại Trạm Y tế tuyến xã, Phòng khám đa khoa khu vực", 07 = "Nhận thuốc theo hẹn (không khám bệnh)". Xem ghi chú Bảng 5, Bảng 8 và các trường `NGAY_RA`, `SO_NGAY_DTRI`. Theo file này, mã XML xuất ra vẫn đúng.

**Đánh giá:**
- "Mã diện 06, 07 trên HIS" nhiều khả năng là **tên hoặc mã hiển thị trong danh mục Diện điều trị** (`HIS_TREATMENT_TYPE`) tại viện, không phải giá trị trên XML.
- **Rủi ro:** nếu viện tự thêm một dòng diện mới mã "07", dòng này có ID khác `ID__NHANTHUOC`. XML sẽ ghi `MA_LOAI_KCB = 10`, sai. Không được thêm dòng mới.
- Chưa có văn bản Phụ lục 01 QĐ 1804/QĐ-BYT (19/6/2026), nên chưa xác nhận được QĐ 1804 có đổi nghĩa mã 06/07 hay không.

**Đề xuất:**
- BA lấy Phụ lục 01 QĐ 1804 và đối chiếu với bảng trên.
- Nếu chỉ khác tên: sửa tên trên đúng 2 dòng cố định (`ID__TYTXA`, `ID__NHANTHUOC`), bật hoạt động dòng 07 nếu viện cần. Đây là sửa dữ liệu, không sửa code.
- Nếu QĐ 1804 đổi nghĩa mã: sửa bảng ánh xạ ở `TreatmentTypeCodeResolver` và `Xml1Processor`, phải phân tích thêm.

### 2.3. XML14 — SO_GIAYHEN_KL

**Quy định:** ghi số Phiếu hẹn khám lại do cơ sở KBCB cấp, theo mẫu tại Phụ lục V Thông tư 01/2025/TT-BYT. Sheet ghi viện muốn định dạng `YYYYxxxxxx` (năm + số thứ tự tăng dần), công ty trả lời "tự động sinh số theo yêu cầu bệnh viện".

**Hiện trạng code:** `SO_GIAYHEN_KL = HIS_TREATMENT.END_CODE` (`Xml14Processor.cs:24`), tức là **số ra viện**. Định dạng "số/năm" đến từ cách MOS sinh `END_CODE`. Model còn có trường `APPOINTMENT_CODE` (mã hẹn khám) mà XML14 chưa dùng.

**Đánh giá:** phản hồi đúng. Đây là câu hỏi nghiệp vụ về nguồn số, không phải lỗi định dạng trong thư viện XML.

**Cần quyết định:**
1. Số phiếu hẹn có phải là số ra viện không? Nếu là số riêng thì dùng `APPOINTMENT_CODE` hay cần dải số mới?
2. Định dạng chốt `YYYYxxxxxx`, reset theo năm. Do backend MOS sinh số (cần kiểm tra cấu hình hiện có). Frontend chỉ đọc lên XML.
3. Số in trên phiếu hẹn và số ghi trên XML phải trùng nhau.

### 2.4. XML14 — NGAY_HEN_KL

**Quy định:** 12 ký tự `yyyymmddHHMM`, không xác định giờ phút thì ghi `0000`. Có nhiều ngày hẹn thì phân cách bằng `;`, kích thước tối đa 200.

**Hiện trạng code:** lấy `HIS_TREATMENT.APPOINTMENT_TIME`, cắt 12 ký tự (`Xml14Processor.cs:41`). Đúng với ca 1 ngày hẹn.

**Đánh giá:**
- Phản hồi đúng hiện trạng: HIS chỉ lưu **một** thời điểm hẹn (`APPOINTMENT_TIME`).
- Muốn ghi nhiều ngày phải sửa cả 3 lớp: thêm cấu trúc lưu nhiều ngày hẹn ở MOS (EFMODEL/API), sửa màn hình kết thúc điều trị và mẫu in phiếu hẹn, rồi mới sửa XML14. Đây là thay đổi lớn, liên quan backend.

**Đề xuất:**
- Giai đoạn này: test ca 1 ngày hẹn (đủ 12 ký tự, đúng giờ phút đã chọn).
- Tách "hẹn nhiều ngày" thành yêu cầu riêng, kèm khảo sát tần suất thực tế tại viện.

### 2.5. XML14 — MA_TTDV

**Quy định:** bản sửa đổi ghi "Để giá trị null".

**Hiện trạng code:**
- Ở chế độ XML 3176, `MA_TTDV = null` (`Xml14Processor.cs:324–328`), nên thẻ bị **bỏ khỏi file**. Đây là cách hiểu "để null" thống nhất cho mọi trường "để null" ở XML6, 9, 12, 13, 14.
- Ở chế độ XML 130, thẻ vẫn ghi mã như cũ.

**Đánh giá:** chưa tái hiện được lỗi. Có 3 khả năng:
1. Viện xuất ở **chế độ XML 130** (không tích XML 3176).
2. Viện test **trước khi cài bản vá** 2.416.0. Bản vá Develop gửi trước đó không mở được màn hình trên 2.416.0; bản vá 2.416.0 gửi ngày 01/12.
3. Viện hiểu "null" là **thẻ rỗng** `<MA_TTDV></MA_TTDV>`, trong khi phần mềm bỏ hẳn thẻ.

**Cần viện cung cấp:** file XML14 đã xuất, thời điểm xuất, chế độ xuất (130 hay 3176), và SHA256 của `His.Bhyt.ExportXml.XML130.XML14.dll` đang chạy, để so với README bản vá. Nếu là khả năng 3, cần BA chốt với BHXH: "để null" là bỏ thẻ hay để thẻ rỗng. Quyết định này áp dụng chung cho mọi trường "để null".

## 3. Câu hỏi cần chốt

| # | Câu hỏi | Ai chốt |
|---|---|---|
| Q1 | Phụ lục 01 QĐ 1804/QĐ-BYT: tên và nghĩa mã 06, 07 có đổi so với QĐ 130 không? | BA |
| Q2 | Số phiếu hẹn khám lại = số ra viện (`END_CODE`) hay số riêng? Định dạng `YYYYxxxxxx` có reset theo năm không? | Viện + BA |
| Q3 | "Để null" là bỏ thẻ hay để thẻ rỗng? Áp dụng chung mọi trường | BA (đối chiếu cổng BHXH) |
| Q4 | Hẹn nhiều ngày có nhu cầu thực tế không, tần suất bao nhiêu? | Viện |
| Q5 | Kết quả `MA_TTDV` của viện xuất ở chế độ nào, phiên bản DLL nào? | Viện |

## 4. Khóa cấu hình — không ảnh hưởng luồng hiện tại

### 4.1. Nguyên tắc

- Mọi thay đổi về code ở mục 2 đều đi sau **một key cấu hình hệ thống** (`HIS_CONFIG`, đọc qua `HisConfigs`). **Không khai key, hoặc để giá trị khác "1", thì XML sinh ra giữ nguyên như hiện tại, giống từng byte.** Chỉ viện nào bật key mới có hành vi mới.
- Key được khai trong SDA với `DEFAULT_VALUE` **để trống**. Thư viện đọc `VALUE`, nếu `VALUE` rỗng thì lấy `DEFAULT_VALUE` (`HisConfigKey.GetConfigData`). Nếu đặt `DEFAULT_VALUE = 1`, mọi viện sẽ bị bật cùng lúc.
- Thư viện đọc key ngay từ danh sách cấu hình đã truyền vào (`InputADO.Configs`, `ConfigData`), giống key `HIS.QD_130_BYT.MA_TTDV_FROM_PROFILE_XML` đang có. Plugin không phải truyền thêm cờ, nên plugin cũ chạy cùng thư viện mới vẫn ra kết quả như cũ.
- Tên key theo nhóm `HIS.QD_130_BYT.*` đang dùng.

### 4.2. Danh sách key

| Key | Giá trị | Không khai / khác "1" (như hiện tại) | Bật = "1" | Áp dụng cho | Mục |
|---|---|---|---|---|---|
| `HIS.QD_130_BYT.CHECKIN.MULTI_CARD_OPTION` | `1` / trống | Check-in chỉ ghi thẻ của lần đổi đối tượng hiện tại (`PatientTypeAlter`) | Ghi tất cả thẻ BHYT của hồ sơ, cùng cách gom như XML1 (bỏ trùng, xếp theo hạn thẻ). `MA_THE_BHYT`, `MA_DKBD`, `GT_THE_TU`, `GT_THE_DEN` nối bằng `;`. **Đã làm 04/12/2026.** Chưa gồm `MA_LOAI_KCB` / `MA_DOITUONG_KCB` nhiều mã: project Check-in chưa tham chiếu `XML130.Common`, nên tách thành bước sau | Check-in | 2.1 |
| `HIS.QD_130_BYT.XML14.SO_GIAYHEN_KL_OPTION` | `1` / trống | `SO_GIAYHEN_KL = END_CODE` (số ra viện) | `SO_GIAYHEN_KL = APPOINTMENT_CODE`. Nếu `APPOINTMENT_CODE` rỗng thì lấy `END_CODE` như cũ để không ra thẻ trống | XML14, cả chế độ 130 và 3176 | 2.3 |
| `HIS.QD_130_BYT.XML3176.NULL_VALUE_OPTION` | `1` / trống | Trường "để null" ở chế độ 3176 bị **bỏ thẻ** (như bản vá hiện tại) | Trường "để null" ghi **thẻ rỗng** `<MA_TTDV></MA_TTDV>`. Áp dụng chung cho mọi trường "để null" ở XML6, 9, 12, 13, 14 | Chỉ chế độ 3176. Chế độ 130 không đổi | 2.5 |

Không cần key cho:
- **Mục 2.2 (`MA_LOAI_KCB` 06/07):** chỉ sửa dữ liệu danh mục, không sửa code.
- **Mục 2.4 (hẹn nhiều ngày):** đây là yêu cầu riêng. Khi làm sẽ thiết kế key cùng cấu trúc lưu trữ mới.

### 4.3. Điểm cần lưu ý khi code

| Key | Chỗ sửa | Để không ảnh hưởng luồng cũ |
|---|---|---|
| `CHECKIN.MULTI_CARD_OPTION` | `His.Bhyt.ExportXml/Base/InputADO.cs`: thêm `List<V_HIS_PATIENT_TYPE_ALTER> ListPatientTypeAlter`. `CheckInProcessor.cs` (dòng 192, 302, 393, 505, 606, 652): rẽ nhánh theo key | Thuộc tính mới mặc định `null`. Key tắt, **hoặc** bên gọi chưa truyền danh sách, thì đi đúng nhánh cũ. Bên gọi cũ không phải sửa |
| `XML14.SO_GIAYHEN_KL_OPTION` | `Xml14Processor.cs:24`, thêm hằng vào `XML14/Base/HisConfigKey.cs` | Chỉ thay nguồn số khi key = "1" **và** `APPOINTMENT_CODE` có giá trị |
| `XML3176.NULL_VALUE_OPTION` | `XML130.Common/Xml3176Rules.NullValue()`: thêm overload nhận danh sách cấu hình. Các processor đang gọi `NullValue()` chuyển sang overload mới | Overload cũ giữ nguyên (trả `null`). Đã nằm trong nhánh `IS_3176`, nên chế độ 130 không bị chạm tới |

### 4.4. Trạng thái triển khai (04/12/2026)

| Key | Trạng thái | Ghi chú |
|---|---|---|
| `CHECKIN.MULTI_CARD_OPTION` | Đã code | Bên gọi truyền danh sách thẻ: TreatmentList (xuất Check-in từ danh sách hồ sơ). Check-in tự động do **MOS** sinh (`api/HisTreatment/ExportXmlCheckIn`) chưa truyền danh sách thẻ nên vẫn ghi 1 thẻ; muốn áp cho luồng này thì phải sửa MOS |
| `XML14.SO_GIAYHEN_KL_OPTION` | Đã code | `APPOINTMENT_CODE` có trong `V_HIS_TREATMENT_12` từ MOS 2.416.0 |
| `XML3176.NULL_VALUE_OPTION` | Đã code | Áp chung cho mọi trường "để null" ở XML1, 6, 9, 12, 13, 14. Chỉ bật sau khi chốt Q3 |

Kết quả chạy thử trên dữ liệu giả lập:
- Tắt key, key = 0, hoặc bật key mà không truyền danh sách thẻ: XML ra giống hệt bản cũ.
- Bật key: chỉ các trường ở bảng 4.2 thay đổi.
- Chế độ 130 bật `NULL_VALUE_OPTION`: vẫn giống từng byte.

### 4.5. Kiểm thử hồi quy

1. **Tắt key** (không khai): xuất cùng bộ hồ sơ mẫu (1 thẻ, nhiều thẻ, có hẹn khám, không hẹn) ở cả 2 chế độ 130 và 3176. So file trước và sau khi cài: **phải giống hệt nhau**.
2. **Bật từng key một**: chỉ các trường ở bảng 4.2 thay đổi, các trường khác giữ nguyên.
3. **Kết hợp phiên bản:** plugin cũ + thư viện mới, key bật. Check-in nhiều thẻ vẫn ra 1 thẻ vì danh sách chưa được truyền. Không được lỗi.

## 5. Kế hoạch đề xuất

| Việc | Điều kiện | Key | Ước lượng |
|---|---|---|---|
| Sửa câu trả lời "12 ký tự" trên sheet (mục 2.1) | Không | — | Ngay |
| Hướng dẫn viện kiểm tra lại `MA_TTDV` theo checklist (mục 2.5) | Không | — | Ngay |
| Khai 3 key trong SDA (`DEFAULT_VALUE` trống) | Không | Cả 3 | Cùng bản vá |
| Check-in ghi nhiều thẻ + nhiều `MA_LOAI_KCB` / `MA_DOITUONG_KCB` | Không | `CHECKIN.MULTI_CARD_OPTION` | 1 ngày code + test, kèm bản vá 2.416.0 |
| Danh mục diện 06/07 (mục 2.2) | Q1 | — | Sửa dữ liệu nếu chỉ khác tên |
| `SO_GIAYHEN_KL` theo số phiếu hẹn | Q2 | `XML14.SO_GIAYHEN_KL_OPTION` | 0,5 ngày nếu dùng `APPOINTMENT_CODE`; phần sinh số thuộc backend |
| Thẻ rỗng thay vì bỏ thẻ cho trường "để null" | Q3 | `XML3176.NULL_VALUE_OPTION` | 0,5 ngày. Chỉ làm nếu BHXH yêu cầu thẻ rỗng |
| Hẹn khám nhiều ngày | Q4 | Thiết kế sau | Yêu cầu riêng (MOS + giao diện + mẫu in + XML14) |
