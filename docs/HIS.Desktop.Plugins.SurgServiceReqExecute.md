# SurgServiceReqExecute — Tài Liệu Module

## 1. Tổng Quan

| Thông tin | Giá trị |
|-----------|---------|
| Plugin ID | HIS.Desktop.Plugins.SurgServiceReqExecute |
| Loại | UserControl |
| Mục đích | Thực hiện yêu cầu dịch vụ phẫu thuật/thủ thuật (PT/PTTT): nhập kết quả, thời gian, ekip, ICD, ảnh, ký số EMR và in ấn. |
| Trạng thái | Đang bảo trì |

## 2. Quy Trình Nghiệp Vụ

### Luồng chính
1. Tiếp nhận yêu cầu dịch vụ PT (HIS_SERVICE_REQ với SERVICE_REQ_TYPE = PT).
2. Nhập thời gian y lệnh / bắt đầu / kết thúc PT, chỉ định kíp mổ, phương pháp, ICD, kết quả mô tả.
3. Cập nhật danh sách VTYT/thuốc tiêu hao (HIS_SERVICE_REQ_MATY hoặc qua HIS_EXP_MEST_MATERIAL — đơn trong kho).
4. Validate quan hệ thời gian giữa PT cha và các đơn VTYT con (DONDT / DONTT).
5. Khi bấm **Kết thúc**: kiểm tra thuốc/vật tư đi kèm trước (Việc 3353, từ 25/09), rồi lưu (`btnSaveClick`), kiểm tra thời gian, rồi gọi Finish. Thiếu thuốc/vật tư thì vẫn lưu dữ liệu nhưng **chặn**, không kết thúc.
6. Lưu, in phiếu, ký số EMR.

### Validate thời gian PT ↔ VTYT con

Áp dụng cho các đơn VTYT con (DONDT — đơn điều trị, DONTT — đơn tủ trực) liên kết với PT cha qua `PARENT_ID`, chỉ khi chứa material có `IS_REQUIRE_TIME_VALIDATE = 1`.

Thứ tự thời gian kỳ vọng: `PT.INTRUCTION < VTYT.INTRUCTION < PT.START < VTYT.START < VTYT.FINISH < PT.FINISH`.

Phân loại điều kiện (cập nhật 2026-05-12):
- **Unconditional required (luôn check)**:
  - `VTYT.INTRUCTION_TIME > 0` — nếu thiếu, báo lỗi và bỏ qua các cross-check cho VTYT này.
  - `PT.INTRUCTION_TIME > 0` — đọc từ `this.serviceReq.INTRUCTION_TIME` của PT cha.
- **Conditional (chỉ check nếu trường đã có giá trị)**: `VTYT.START_TIME`, `VTYT.FINISH_TIME`, `PT.START_TIME`, `PT.FINISH_TIME`. Không bắt buộc nhập.
- **Cross-checks** — chỉ validate khi **cả hai** trường input của rule đều `> 0`:
  - R2: `PT.INTRUCTION < VTYT.INTRUCTION`
  - R3: `VTYT.INTRUCTION < PT.START`
  - R4: `PT.START < VTYT.START`
  - R5: `VTYT.START < VTYT.FINISH`
  - R6: `VTYT.FINISH < PT.FINISH`

### Chẩn đoán — nguyên nhân tử vong & không khuyến khích bệnh chính (Việc 2.6)

3 combo chẩn đoán dùng control tùy chỉnh (chung `dataIcds`): `cboIcd1` (CĐ chính), `cboIcd2` (CĐ trước PT), `cboIcd3` (CĐ sau PT).

- **Ẩn nguyên nhân tử vong** (`IS_DEATH_CAUSE_ONLY = 1`): lọc trong `DataToComboChuanDoanTD` (nhánh `dataIcds`) → ẩn khỏi cả 3 combo; giữ `dataIcds` đầy đủ để `FillDataToCboIcd` hiển thị giá trị đã lưu. Không áp dụng YHCT.
- **Cảnh báo `IS_NOT_RECOMMEND_MAIN = 1`**: chỉ cho **CĐ chính `cboIcd1`** khi chọn/sửa (`ChangecboChanDoanTD`, `LoadIcdCombo`, gate `cbo == cboIcd1`). Chọn Không → xóa, chọn lại.
- **Không kiểm tra khi lưu (B)**: nút KTĐT mở plugin `HIS.Desktop.Plugins.TreatmentFinish` riêng; kết quả/tử vong xử lý ở plugin đó.
- **CHƯA làm — chẩn đoán phụ**: popup phụ dùng shared plugin `HIS.Desktop.Plugins.SecondaryIcd` (load `HIS_ICD` riêng). Để ẩn death-cause ở popup phụ cần cập nhật shared plugin đó (ảnh hưởng nhiều chức năng + có vấn đề build licx/prebuild) → cần quyết định riêng.

### Lưu lược đồ (ảnh) vào Mẫu PTTT

Tab **Lược đồ** cho phép gắn ảnh vào dịch vụ (lưu file đính kèm `HIS_SERE_SERV_FILE` qua FSS). Khi lưu Mẫu PTTT (`btnSavePtttTemp`), ảnh được lưu cùng mẫu dưới dạng danh sách ID thư viện ảnh trong `HIS_SERE_SERV_PTTT_TEMP.TEXT_LIB_IDS`.

- **ADO ảnh `ImageADO`** có thêm `TextLibId` (long?, **runtime only — KHÔNG persist DB**): ID bản ghi thư viện `HIS_TEXT_LIB` nguồn nếu biết.
  - Tải ảnh từ máy (`btnCreateImageLuuDo`) → `TextLibId = null`.
  - Chọn ảnh từ thư viện (`btnImagePublic` → `SelectListImageTemp`) hoặc tải từ Mẫu PTTT (`cboPtttTemp_EditValueChanged` → `SelectListImageTemp`) → sau khi tạo file đính kèm, lưu mapping `ID file đính kèm → ID thư viện gốc`, rồi gán `TextLibId` cho ADO ảnh sau khi reload (`AssignTextLibIdToImageADOs`).
  - Tải lại ảnh khi mở dịch vụ (`ProcessLoadSereServFile`) → `TextLibId = null` (không biết ID gốc vì không persist).
- **Điều kiện cho lưu mẫu**: có ≥ 1 trường nghiệp vụ HOẶC ≥ 1 ảnh đính kèm. Nếu chỉ có ảnh → tạo `HIS_SERE_SERV_PTTT_TEMP` rỗng để lưu.
- **Khi Save trong `FormPtttTemp`** (theo pattern HisSereServPtttTemp.SaveProcess — build DTO + upload + POST cùng chỗ):
  - Mỗi ảnh: `TextLibId` có giá trị → dùng lại; null → đọc bytes (stream runtime, fallback tải từ URL), encode base64 → bytes UTF-8, POST `api/HisTextLib/Create` (loại ảnh `HIS_LIB_TYPE.ID__IMAGE`, nhãn = tên file, public trong khoa `IS_PUBLIC_IN_DEPARTMENT=1`, gán `DEPARTMENT_ID` hiện tại). Thành công → cập nhật `TextLibId`; **thất bại → cảnh báo và DỪNG, không tạo mẫu**.
  - Loại trùng → ghép chuỗi dấu phẩy → `TEXT_LIB_IDS` → POST `api/HisSereServPtttTemp/Create`.

### Chặn kết thúc khi dịch vụ chưa có thuốc, vật tư đi kèm (Việc 3353 / 57799 — PT-56272)

Mức xử lý hiện hành là **CHẶN** (chốt 22/09/2026; bản đầu 18/09 chỉ cảnh báo Yes/No). Màn này có **2 đường kết thúc**, cả hai đều qua kiểm tra (sửa 25/09/2026):

1. **Ô "KT:" (`chkKetThuc`, mặc định tick) + Lưu**: `btnSaveClick()` gửi `IsFinished = true` qua `api/HisServiceReq/SurgUpdate(List)`, backend chuyển y lệnh sang Hoàn thành. Các nút gọi `btnSaveClick`: Lưu / Ctrl+S, Kết thúc, Chỉ định trong kíp, DV phát sinh, DV không phát sinh GPBL. Trước khi đặt `IsFinished = true` (nhánh lưu nhóm và nhánh lưu 1 dịch vụ) gọi `IsMediMateFinishAllowed()`; bị chặn thì giữ `IsFinished = false`, vẫn lưu, không đóng tab (`chkClose`).
2. **Nút Kết thúc** (`finishClick()`): gọi `IsMediMateFinishAllowed()` **TRƯỚC** `btnSaveClick(true)`, truyền kết quả qua field `mediMateFinishAllowed` để `btnSaveClick` dùng lại, không hiện hộp lần 2. Bị chặn thì vẫn lưu rồi `return`, không gọi `FinishWithTime`.

```csharp
this.mediMateFinishAllowed = null;
bool isMediMateAllowed = IsMediMateFinishAllowed();
this.mediMateFinishAllowed = isMediMateAllowed;
try { isSaved = btnSaveClick(true); } finally { this.mediMateFinishAllowed = null; }
if (!isSaved || !isMediMateAllowed) return;
```

`IsMediMateFinishAllowed()`: y lệnh đã Hoàn thành (`SERVICE_REQ_STT_ID = ID__HT`, viện cho sửa sau kết thúc) → cho qua, giữ đồng bộ `FINISH_TIME` như cũ. Lời gọi thư viện nằm ở `CallCheckRequireMediMate()` đánh dấu `NoInlining`, nên thiếu hoặc lệch DLL thư viện vẫn fail-open, không làm hỏng nút Lưu. Danh sách kiểm tra lấy từ `GetSereServsToCheckMediMate()`: cả y lệnh (`sereServbyServiceReqs`) nếu có, không thì dịch vụ đang xử lý.

Điều kiện nghiệp vụ:
- Dịch vụ bật cờ `HIS_SERVICE.IS_REQUIRE_MEDI_MATE = 1` mà chưa có dòng thuốc/vật tư con còn hiệu lực (`HIS_SERE_SERV.PARENT_ID` = ID dịch vụ, loại Thuốc/Vật tư, chưa hủy, `IS_NO_EXECUTE != 1`) → **CHẶN**, `finishClick()` `return`, KHÔNG gọi `api/HisServiceReq/Finish`.
- Hộp thông báo **chỉ có nút OK** — không Yes/No, không "nút mặc định": *"Không kết thúc được. Dịch vụ chưa có thuốc, vật tư đi kèm:\n{0}\nVui lòng kê thuốc, vật tư đi kèm cho các dịch vụ trên rồi kết thúc lại."* Thư viện (`CheckRequireMediMateManager.ConfirmFinish`) **luôn trả `false`** khi còn dịch vụ thiếu.
- Nhiều dịch vụ thiếu trong **một** lần kết thúc → **một** thông báo liệt kê đủ (mã – tên), chặn cả lần kết thúc đó.
- Đường thoát duy nhất: kê bổ sung thuốc/vật tư đi kèm rồi bấm Kết thúc lại — nút **Kê đơn dược** (`btnAssignPre_Click` — `SurgServiceReqExecuteControl.cs:1899`, truyền dịch vụ vào `AssignPrescriptionADO` dòng 1913) và nút **Tủ trực** (`btnTuTruc_Click` — dòng 2011, `AssignPrescriptionADO` dòng 2025) ở màn PTTT đều truyền dịch vụ đang xử lý nên thuốc kê ra sinh `PARENT_ID`; hoặc bỏ tick cờ cho dịch vụ đó trong danh mục Dịch vụ kỹ thuật.
- **Fail-open**: lỗi API / mất mạng / Backend cũ chưa có cột → KHÔNG chặn, cho kết thúc bình thường, ghi `LogSystem.Warn`.
- Không có key config — chỉ phụ thuộc cờ tick theo từng dịch vụ, đọc "sống" qua `api/HisService/Get` nên sửa danh mục có hiệu lực ngay.
- Bị chặn thì dữ liệu kíp mổ / thời gian vừa nhập vẫn được lưu (lưu với `IsFinished = false`); y lệnh chỉ chưa chuyển sang Hoàn thành, người dùng không mất dữ liệu. Nếu lần lưu bị hủy vì kiểm tra khác (kíp, vô cảm, trùng máy...) thì không lưu, như cũ.
- Lưu từng dịch vụ (không tick lưu nhóm) vẫn kiểm cả y lệnh, nên hộp chặn có thể nêu dịch vụ khác của cùng y lệnh. Chấp nhận, vì kết thúc là kết thúc cả y lệnh.

## 3. EFMODEL Sử Dụng

| Entity | Loại | Mục đích |
|--------|------|----------|
| HIS_SERVICE_REQ / V_HIS_SERVICE_REQ | Table/View | Yêu cầu dịch vụ PT và VTYT con |
| HIS_SERVICE_REQ_MATY | Table | VTYT tiêu hao khai báo theo service request |
| HIS_EXP_MEST / HIS_EXP_MEST_MATERIAL | Table | VTYT thực xuất kho (đơn trong kho) |
| HIS_MATERIAL_TYPE | Table | Loại vật tư — cờ IS_REQUIRE_TIME_VALIDATE |
| V_HIS_SERE_SERV_5 | View | Dịch vụ đã thực hiện kèm giá |
| HIS_SERE_SERV_PTTT | Table | Thông tin PTTT (stent, phương pháp) |
| HIS_SERE_SERV_PTTT_TEMP | Table | Mẫu PTTT — `TEXT_LIB_IDS` lưu danh sách ID thư viện ảnh (lược đồ) |
| HIS_SERE_SERV_FILE | Table | File đính kèm ảnh/lược đồ của dịch vụ (URL trỏ FSS) |
| HIS_TEXT_LIB | Table | Thư viện ảnh/văn bản — lược đồ lưu loại ảnh (`HIS_LIB_TYPE.ID__IMAGE`) |

## 4. UI Layout

UC chính: `SurgServiceReqExecuteControl` (UserControlBase).
Embedded UC: `HIS.UC.Icd`, `HIS.UC.SecondaryIcd`, `HIS.UC.DateEditor`, `UCEkipUser`.

## 5. API Endpoints

| Action | URI |
|--------|-----|
| Lấy service req con | HIS_SERVICE_REQ_GET |
| Lấy SERVICE_REQ_MATY | HIS_SERVICE_REQ_MATY_GET |
| Lấy EXP_MEST | HIS_EXP_MEST_GET |
| Lấy EXP_MEST_MATERIAL | HIS_EXP_MEST_MATERIAL_GET |
| Lấy/Tạo/Xóa file đính kèm ảnh | HIS_SERE_SERV_FILE_GET / _CREATE / _DELETE / _UPDATE |
| Tạo mẫu PTTT | api/HisSereServPtttTemp/Create |
| Tạo thư viện ảnh (lược đồ) | api/HisTextLib/Create |

Tập trung trong `RequestUriStore.cs`. Tất cả qua `ApiConsumers.MosConsumer`.

## 6. Dependencies

### Library Plugins
- `HIS.Desktop.Plugins.Library.EmrGenerate` — ký số EMR cho phiếu in.
- `HIS.Desktop.Plugins.Library.CheckRequireMediMate` — **chặn** kết thúc khi dịch vụ bật cờ "Có thuốc, vật tư đi kèm" mà chưa kê (Việc 3353). Reference qua HintPath `..\..\..\..\LIB\HIS\HIS.Desktop.Plugins.Library.CheckRequireMediMate\HIS.Desktop.Plugins.Library.CheckRequireMediMate.dll` (`HIS.Desktop.Plugins.SurgServiceReqExecute.csproj:111-113`).

### Inter-Plugin
- Mở dialog `frmEkipTemp`, `FormPtttTemp`, `FormPtttMethod`, `FormImageTemp` (cùng plugin).

## 7. Print

Nhiều phiếu in PTTT — quản lý qua `SurgServiceReqExecuteControl__Print_Init.cs` + `Base/PrintTypeCodeWorker.cs`, dùng `MPS.MpsPrinter.Run` trực tiếp với PDO tương ứng.

### Mps000324 — Phiếu thanh toán PT/TT

Builder: `Mps000324(printTypeCode, fileName, ref result)`. PDO: `MPS.Processor.Mps000324.PDO.Mps000324PDO`.

**Key/dataset bổ sung (2026-08-20)** — mẫu `Mps000324.xlsx` cũ không tham chiếu nên vẫn chạy y nguyên; mẫu mới muốn dùng thì thêm tag tương ứng.

Dataset master-detail mới (song song với `ServiceTypes` ↔ `SereServFollow` cũ):

| Dataset | Trường | Ý nghĩa |
|---------|--------|---------|
| `Groups` | `ID`, `NUM_ORDER`, `NUM_ORDER_ROMAN`, `SERVICE_TYPE_ROMAN`, `SERVICE_TYPE_CODE`, `SERVICE_TYPE_NAME`, `ITEM_COUNT`, `TOTAL_AMOUNT` | Nhóm theo `HIS_SERVICE_TYPE`, kèm số La Mã + tổng tiền nhóm |
| `Items` | `GROUP_ID`, `NUM_ORDER`, `NUM_ORDER_IN_GROUP`, `SERE_SERV_ID`, `SERVICE_CODE`, `SERVICE_NAME`, `SERVICE_UNIT_NAME`, `AMOUNT`, `PRICE`, `INTO_MONEY`, `PATIENT_TYPE_ID/CODE/NAME`, `NOTE`, `IS_EXPEND`, `EXPEND_NOTE` | Dòng chi tiết; `INTO_MONEY = AMOUNT × PRICE`. **`NOTE`**: hao phí → `"Hao Phí"`, còn lại → `PATIENT_TYPE_NAME` (đối tượng thanh toán) |
| `EkipRoles` | `EXECUTE_ROLE_ID`, `EXECUTE_ROLE_CODE`, `EXECUTE_ROLE_NAME`, `NUM_ORDER`, `USER_COUNT`, `USERNAMES`, `LOGINNAMES`, `IS_SURG_MAIN` | **Vai trò kíp mổ lấy từ bảng `HIS_EXECUTE_ROLE`** — mẫu in KHÔNG hardcode mã vai |
| `EkipRolesUsed` | (như `EkipRoles`) | Chỉ vai trò **có người**, `NUM_ORDER` đánh lại liên tục — dùng cho khối ekip trên phiếu |

Quan hệ: `Groups.ID` ↔ `Items.GROUP_ID`. `PRICE`/`INTO_MONEY`/`TOTAL_AMOUNT` để `null` khi không có giá → ô trên mẫu để trống.

**Cột "Ghi chú" — luật kết hợp:**

Cột này bind `<#Items.NOTE;>`:

| Dòng | Hiển thị |
|------|----------|
| `IS_EXPEND = 1` (hao phí) | `"Hao Phí"` |
| Còn lại | `PATIENT_TYPE_NAME` — đối tượng thanh toán của **chính dòng dịch vụ** (`HIS_SERE_SERV.PATIENT_TYPE_ID` → `HIS_PATIENT_TYPE`) |

Nhờ vậy vừa khớp mẫu Word (có cả "Hao Phí" lẫn "Thu Phí"), vừa đổi theo khi user chuyển đối tượng thanh toán từ Thu phí sang Dịch vụ ở màn hình thực hiện PTTT.

Hai bẫy khi lấy trường này:
- `SereServFollows` gọi `api/HisSereServ/Get` — **endpoint thường, không phải view** → mọi cột view (`PATIENT_TYPE_NAME`, `SERVICE_TYPE_NAME`, `SERVICE_UNIT_NAME`…) trả về `null`. Phải tra cứu từ `PATIENT_TYPE_ID` qua danh mục `HIS_PATIENT_TYPE` (truyền vào PDO qua `BackendDataWorker.Get<HIS_PATIENT_TYPE>()`), y như cách `ProcessListSereServ` đang đổ `SERVICE_UNIT_NAME`.
- `IS_EXPEND` (cờ hao phí) **khác** `PATIENT_TYPE_ID` (đối tượng thanh toán). "Thu phí" là một bản ghi trong `HIS_PATIENT_TYPE` (mã lấy từ config `MOS.HIS_PATIENT_TYPE.PATIENT_TYPE_CODE.HOSPITAL_FEE`) chứ không phải giá trị của `IS_EXPEND`. Nếu chỉ lấy `IS_EXPEND` thì đổi đối tượng thanh toán sẽ không làm cột đổi theo — đó chính là lỗi đã sửa ngày 21/08/2026. Diễn giải thuần theo cờ hao phí vẫn giữ ở trường riêng `EXPEND_NOTE`.

**Khối kíp mổ — 2 cách dùng:**
- Khối động (khuyến nghị): lặp `<#EkipRoles.EXECUTE_ROLE_NAME;>` + `<#EkipRoles.USERNAMES;>`. Nhãn vai trò lấy từ danh mục nên đổi danh mục là mẫu tự đổi theo. Vai trò không có người vẫn liệt kê với `USER_COUNT = 0` → lọc bằng FlexCel filter nếu chỉ muốn vai có người.
- Ô chữ ký vị trí cố định: dùng key theo mã vai `USERNAMES_EXECUTE_ROLE_{CODE}` + nhãn `EXECUTE_ROLE_NAME_{CODE}` (nhãn cũng lấy từ danh mục).

Danh mục lấy qua `BackendDataWorker.Get<HIS_EXECUTE_ROLE>()`, fallback `api/HisExecuteRole/Get` rồi nạp lại cache (`GetExecuteRolesForMps000324`). Mất danh mục → fallback dùng `EXECUTE_ROLE_NAME` sẵn có trên `V_HIS_EKIP_USER`, ghi `LogSystem.Warn`.

Single key mới:

| Key | Nguồn |
|-----|-------|
| `BARCODE_IN_CODE_STR`, `BARCODE_TREATMENT_CODE_STR` | Ảnh Code128 từ `HIS_TREATMENT.IN_CODE` / `TREATMENT_CODE` |
| `BED_CODE_STR`, `BED_NAME_STR`, `BED_ROOM_NAME_STR`, `BED_ROOM_BED_STR` | `V_HIS_BED_LOG` mới nhất của lần điều trị |
| `START_TIME_SEPARATE_STR`, `FINISH_TIME_SEPARATE_STR` | "08 giờ 00 phút, Ngày 27 tháng 05 năm 2026" |
| `TICKET_NUMBER_STR` | `SERVICE_REQ_CODE + " - " + NUM_ORDER` |
| `PTTT_NOTE_STR` | `V_HIS_SERE_SERV_PTTT.OTHER` |
| `MAIN_SERVICE_NAME_STR` | `sereServ.TDL_SERVICE_NAME` (tên PT/TT chính) |
| `REAL_PTTT_METHOD_STR` | `REAL_PTTT_METHOD_CODE + " " + REAL_PTTT_METHOD_NAME` |
| `GRAND_TOTAL_AMOUNT` | Tổng chi phí các khoản |
| `SURG_MAIN_USERNAME_STR` | Tên PTV chính — nhận diện qua cờ `HIS_EXECUTE_ROLE.IS_SURG_MAIN`, không cần mã vai |
| `USERNAMES_EXECUTE_ROLE_{CODE}`, `LOGIN_NAMES_EXECUTE_ROLE_{CODE}` | Gộp **tất cả** thành viên cùng vai bằng `", "` (khác `USERNAME_EXECUTE_ROLE_{CODE}` cũ chỉ giữ 1 người) |
| `EXECUTE_ROLE_NAME_{CODE}` | Tên vai trò lấy từ `HIS_EXECUTE_ROLE` — nhãn khối ekip không viết cứng trên mẫu |

Key đã có sẵn nhưng mẫu cũ chưa dùng — không cần code thêm: `TDL_HEIN_CARD_NUMBER` (thẻ BHYT), `PATIENT_TYPE_NAME` (đối tượng), `SERVICE_REQ_CODE`, `TDL_SERVICE_NAME`, `REAL_PTTT_METHOD_CODE/NAME`, `OTHER`; và các key chung `CURRENT_DATE_SEPARATE_STR`, `CURRENT_TIME_STR`, `CURRENT_LOGINNAME`, `CURRENT_USERNAME`.

### Mẫu in mới — `Mps000324_ThanhQuyetToan_MOI.xlsx`

Dựng theo mẫu Word `Phiếu thanh quyết toán phẩu thuật.doc`. Đặt cạnh mẫu cũ trong `Tmp\Mps\Mps000324\`, **chưa thay thế** `Mps000324.xlsx`.

Bố cục 7 cột (A=STT, B=Tên, C=Đơn vị, D=Số lượng, E=Đơn giá, F=Thành tiền, G=Ghi chú), A4 dọc, fit-to-width.

| Vùng | Dòng | Nội dung |
|---|---|---|
| Đơn vị + barcode | 1–2 | `PARENT_ORGANIZATION_NAME`, `ORGANIZATION_NAME`, `BARCODE_IN_CODE_STR` |
| Tiêu đề | 4 | PHIẾU THANH TOÁN PHẪU THUẬT - THỦ THUẬT |
| Hành chính | 6–15 | Họ tên/tuổi/giới, khoa + phòng-giường, thẻ BHYT + đối tượng, CĐ trước/sau mổ, giờ PT, số phiếu + ghi chú, tên DV chính, PP thực tế, loại PT + PP vô cảm |
| Kíp mổ | 17 | Band `EkipRolesUsed` — 1 dòng/1 vai, nhãn lấy từ danh mục |
| Header bảng | 19 | Lặp mỗi trang qua **Print Titles** |
| Band nhóm | 20 | `Groups.NUM_ORDER_ROMAN`, `SERVICE_TYPE_NAME`, `TOTAL_AMOUNT` |
| Band chi tiết | 21 | `Items.*` |
| Tổng cộng | 22 | `GRAND_TOTAL_AMOUNT` |
| Ngày + chữ ký | 24–28 | `CURRENT_DATE_SEPARATE_STR`, 4 ô ký, PTV chính điền từ `SURG_MAIN_USERNAME_STR` |
| Chân trang | footer | `Tờ : [&P - &N]` + `&T` (mã Excel gốc, không phụ thuộc FlexCel) |

**Defined name BẮT BUỘC** — FlexCel chỉ lồng được master-detail khi vùng master bao trùm vùng detail:

```
__EkipRolesUsed__ = Sheet1!$A$17:$G$17
__Groups__        = Sheet1!$A$20:$G$21   <- bao trùm detail
__Items__         = Sheet1!$A$21:$G$21   <- lồng bên trong
```

Mẫu `Mps000324.xlsx` cũ chỉ khai báo `__SereServFollow__` mà **thiếu** `__ServiceTypes__` → nhóm không lồng được. Mẫu Mps000002 (đang chạy thật) dùng đúng cách trên.

Template KHÔNG nằm trong git — lưu ở cấu hình print type backend, cache xuống `Tmp\Mps\`. Muốn dùng phải upload lên print type `Mps000324`.

**Deploy**: sửa PDO → build `MPS.Processor.Mps000324.PDO` rồi copy DLL vào `lib/MPSv2/MPS.PDO/` (plugin tham chiếu qua HintPath này).

## 8. Changelog

| Ngày | Người sửa | Mô tả thay đổi |
|------|-----------|-----------------|
| 2026-05-12 | sinhnt | Nới điều kiện validate `ValidateVtytTimeWithParentPT`: chỉ INTRUCTION_TIME của VTYT và PT là bắt buộc; START_TIME / FINISH_TIME của cả VTYT và PT chuyển sang conditional — mỗi cross-check (R2–R6) chỉ chạy khi cả hai trường input của rule đều > 0. |
| 16/06/2026 | huyvu20 | **Việc 2.6**: Ẩn chẩn đoán nguyên nhân tử vong (`IS_DEATH_CAUSE_ONLY`) khỏi 3 combo CĐ (chính/trước/sau PT), giữ giá trị đã lưu (trừ YHCT); cảnh báo `IS_NOT_RECOMMEND_MAIN` khi chọn/sửa CĐ chính `cboIcd1`; thêm message `BenhKhongKhuyenKhichDungLamBenhChinh` (vi/en/my). Chẩn đoán phụ qua shared plugin SecondaryIcd chưa sửa. |
| 19/06/2026 | huyvu20 | **Lưu lược đồ vào Mẫu PTTT**: thêm `ImageADO.TextLibId` (runtime only); `SelectListImageTemp` build mapping file đính kèm → ID thư viện và gán `TextLibId` qua `AssignTextLibIdToImageADOs`; `btnSavePtttTemp` cho lưu mẫu khi chỉ có ảnh, truyền danh sách ảnh sang `FormPtttTemp`; `FormPtttTemp.btnSave` build `TEXT_LIB_IDS` (dùng lại `TextLibId` hoặc tạo mới qua `api/HisTextLib/Create`), thất bại thì dừng; thêm message `LuuLuocDoThatBaiKhongTheLuuMau` (vi/en/my). |
| 23/06/2026 | huyvu20 | **Fix lỗi không load được lược đồ khi chọn Mẫu PTTT**: `cboPtttTemp_EditValueChanged` đổi từ `BackendDataWorker.Get<HIS_TEXT_LIB>()` (filter null, thiếu `CAN_VIEW` → `CONTENT` null) sang gọi `api/HisTextLib/Get` với `filter.IDs` + `filter.CAN_VIEW = true` + `LIB_TYPE_ID` để backend trả về `CONTENT` (bytes ảnh). Thêm guard bỏ qua bản ghi `CONTENT` rỗng trong `SelectListImageTemp` (cả 2 nhánh nhóm/đơn) để tránh 1 bản ghi lỗi làm hỏng cả lô. |
| 02/07/2026 | dangth2 | **Việc 2891 - mục 4.1.6 (chạy thận)**: (1) **R18 - Pre-fill Máy thực hiện**: thêm helper `PrefillMachineFromServiceReq()` gợi ý `cboMachine` = `V_HIS_SERVICE_REQ.MACHINE_ID` (Máy chốt ở Chỉ định) khi mức dịch vụ `HIS_SERE_SERV_EXT.MACHINE_ID` chưa có Máy; gọi cuối `LoadSereServExt()` và `FillDataFromSereServLast()`; ĐD/BS được sửa; khi lưu vẫn ghi vào `HIS_SERE_SERV_EXT.MACHINE_ID` (logic sẵn có ở `___Process.cs`) → đồng bộ Máy 2 chiều. (2) **Delta 23169 - nút Tủ trực**: `btnTuTruc_Click` bổ sung truyền `assignPrescription.ExpMestTemplateId = serviceReq.EXP_MEST_TEMPLATE_ID` (Gói vật tư BS chốt) sang `AssignPrescriptionPK` → tự gọi `InitDataByExpMestTemplate()` fill grid kê đơn theo Gói. |
| 20/08/2026 | khainq | **Mps000324 — bổ sung trường cho mẫu Phiếu thanh quyết toán PT/TT**: thêm ADO `Mps000324GroupADO` + `Mps000324ItemADO`; PDO thêm `bedLog`/`Groups`/`Items` và constructor overload 12 tham số (ctor cũ giữ nguyên); Processor thêm `BuildDetailData()` (gom nhóm, STT toàn phiếu + STT trong nhóm, thành tiền, tổng nhóm, tổng cuối), `SetSingleKeyExtend()` (barcode, giường, số phiếu, ghi chú, PP thực tế, ekip gộp nhiều người), hiện thực `SetBarcodeKey()` (Code128) + `barCodeTag.ProcessData`; `ProcessListSereServ` đổi `FirstOrDefault` trong loop → Dictionary; caller thêm `GetLastBedLogForMps000324` + `GetExecuteRolesForMps000324`. Khối kíp mổ sinh từ **danh mục `HIS_EXECUTE_ROLE`** (dataset `EkipRoles` + key `EXECUTE_ROLE_NAME_{CODE}`), mẫu in không hardcode mã vai `_01.._08` nữa. **Thuần bổ sung — key/dataset cũ không đổi nên mẫu `Mps000324.xlsx` hiện tại chạy y nguyên.** |
| 18/09/2026 | dangth2 | **Việc 3353 (PT-56272) — Cảnh báo dịch vụ chưa có thuốc, vật tư đi kèm khi kết thúc PTTT.** Trong `finishClick()` (`SurgServiceReqExecuteControl.cs`), sau `CheckLessTime` và trước `if (valid)` (tức sau `btnSaveClick(true)` nên dữ liệu kíp/thời gian đã được lưu), thêm lời gọi `CheckRequireMediMateManager.CheckBeforeFinish(sereServbyServiceReqs)` (fallback `this.sereServ` khi danh sách rỗng): dịch vụ có `HIS_SERVICE.IS_REQUIRE_MEDI_MATE = 1` mà chưa có dòng thuốc/vật tư con (`HIS_SERE_SERV.PARENT_ID`) → hỏi Yes/No (mặc định No), No thì `return`. Không chặn, không key config. Thêm reference thư viện `HIS.Desktop.Plugins.Library.CheckRequireMediMate`. |
| 22/09/2026 | dangth2 | **Việc 3353 (PT-56272) — đổi mức xử lý từ CẢNH BÁO sang CHẶN** (chốt anh Cảnh 22/09/2026; áp dụng cả 3 nhóm CLS + PTTT + Xét nghiệm, tổng 5 màn). Ở màn Thực hiện PTTT vị trí chèn trong `finishClick()` giữ nguyên (sau `btnSaveClick(true)` + `CheckLessTime`, trước `if (valid)` — `SurgServiceReqExecuteControl.cs:1625-1631`), nhưng thư viện `CheckRequireMediMateManager` đổi hành vi: hộp thông báo **chỉ có nút OK** (bỏ Yes/No, bỏ khái niệm "nút mặc định"), câu mới *"Không kết thúc được. Dịch vụ chưa có thuốc, vật tư đi kèm:\n{0}\nVui lòng kê thuốc, vật tư đi kèm cho các dịch vụ trên rồi kết thúc lại."*; `ConfirmFinish` **luôn trả `false`** khi còn dịch vụ thiếu → `finishClick()` `return`, KHÔNG gọi `api/HisServiceReq/Finish`. Đường thoát duy nhất là kê bổ sung thuốc/vật tư đi kèm rồi kết thúc lại (hoặc bỏ tick cờ cho dịch vụ trong danh mục). **Fail-open giữ nguyên**: lỗi API / mất mạng / Backend cũ chưa có cột → không chặn, ghi `LogSystem.Warn`. Điểm chặn vẫn nằm sau `btnSaveClick(true)` nên dữ liệu kíp/thời gian đã được lưu trước khi bị chặn. Phần API cho hệ thống PACS **đã bỏ khỏi phạm vi** (PACS tự làm bên họ). Commit `31aa33102` (cảnh báo → chặn), `359ff8013` (bổ sung màn thứ 5 `TestServiceExecute`), DLL test `052c55c03`. |
| 25/09/2026 | dangth2 | **Việc 3353 / 57799 — vá đường lọt ô "KT:" (`chkKetThuc`, mặc định tick).** Tester báo "chưa được"; rà lại thấy (1) bấm **Lưu / Ctrl+S / Chỉ định trong kíp / DV phát sinh** khi ô KT tick sẽ gửi `IsFinished = true` qua `api/HisServiceReq/SurgUpdate(List)` → backend hoàn thành y lệnh ngay, không qua kiểm tra; (2) nút **Kết thúc** gọi `btnSaveClick(true)` TRƯỚC khi kiểm tra nên y lệnh đã hoàn thành rồi hộp chặn mới hiện. Sửa: trong `btnSaveClick` chỉ đặt `IsFinished = true` khi `IsMediMateFinishAllowed()` cho qua; bị chặn thì vẫn lưu dữ liệu PTTT, không kết thúc, không đóng tab (`chkClose`). `finishClick()` kiểm tra TRƯỚC `btnSaveClick(true)` và truyền kết quả qua field `mediMateFinishAllowed` để hộp chặn chỉ hiện 1 lần; bị chặn thì lưu rồi `return`. Helper `GetSereServsToCheckMediMate()` (cả y lệnh nếu có `sereServbyServiceReqs`, không thì dịch vụ đang xử lý). Build trên nền Develop `adfecba4e` (có sửa của phuongnm `f06336268`). DLL test: HISTEST `a13c6cb21`. |
| 30/11/2026 | DANGTH | TN-101 (V+ 63007, tài liệu 3688): khi Lưu kèm kết thúc, truyền máy đang tích (currentMachineIds_MultiMachine) cho thư viện kiểm "Bắt buộc có máy cận lâm sàng". |

## 9. Test Cases

### Mps000324 — bổ sung trường (20/08/2026)
- [ ] In Mps000324 với mẫu `Mps000324.xlsx` **hiện tại** → kết quả giống hệt trước khi sửa (nhóm theo loại DV, 4 cột Tên/SL/ĐVT/Đơn giá, khối ekip `USERNAME_EXECUTE_ROLE_xx`).
- [ ] Y lệnh không có dịch vụ con → `Groups`/`Items` rỗng, `GRAND_TOTAL_AMOUNT` = 0, không lỗi.
- [ ] Y lệnh có thuốc + vật tư + dịch vụ khác → `Items` đủ dòng, `NUM_ORDER` chạy liên tục toàn phiếu, `NUM_ORDER_IN_GROUP` reset theo nhóm.
- [ ] Dòng hao phí (`IS_EXPEND = 1`) → cột Ghi chú hiện "Hao Phí".
- [ ] Dòng không hao phí → cột Ghi chú hiện **đối tượng thanh toán**; đổi từ Thu phí sang Dịch vụ → in lại thấy "Dịch vụ".
- [ ] Dòng có `PATIENT_TYPE_ID` không nằm trong danh mục → Ghi chú để trống, không lỗi.
- [ ] `EXPEND_NOTE` vẫn trả "Hao Phí"/"Thu Phí" theo cờ `IS_EXPEND` (độc lập với cột Ghi chú).
- [ ] Dòng `PRICE = 0` → `PRICE`/`INTO_MONEY` null → ô trên mẫu để trống; nhóm toàn dòng giá 0 → `TOTAL_AMOUNT` null.
- [ ] `INTO_MONEY` = `AMOUNT × PRICE` với số lượng lẻ (0,02 × 121.800.000 = 2.436.000).
- [ ] `GRAND_TOTAL_AMOUNT` = tổng các `Groups.TOTAL_AMOUNT`.
- [ ] Một vai kíp mổ có 2 người → `USERNAMES_EXECUTE_ROLE_{CODE}` chứa cả 2 (ngăn `", "`), `USERNAME_EXECUTE_ROLE_{CODE}` cũ **không đổi hành vi**.
- [ ] `EkipRoles` liệt kê đúng các vai trong `HIS_EXECUTE_ROLE` (IS_ACTIVE=1, IS_DELETE=0), sắp theo `EXECUTE_ROLE_CODE`.
- [ ] Vai trò không có người trong kíp → vẫn có dòng trong `EkipRoles` với `USER_COUNT = 0`, `USERNAMES` rỗng.
- [ ] Đổi tên vai trong danh mục `HIS_EXECUTE_ROLE` → nhãn trên phiếu đổi theo (không phải sửa mẫu).
- [ ] Xoá cache `HIS_EXECUTE_ROLE` → `GetExecuteRolesForMps000324` gọi API và nạp lại cache, phiếu vẫn đủ vai.
- [ ] Lần điều trị chưa có giường → `BED_*_STR` rỗng, không lỗi.
- [ ] `IN_CODE` rỗng → không sinh barcode, không lỗi.

### Pre-fill Máy thực hiện + Tủ trực theo Gói (2891 - 4.1.6)
- [ ] Mở y lệnh chạy thận có Máy ở Chỉ định, chưa từng lưu Máy mức dịch vụ → `cboMachine` + `txtMachineCode` tự điền Máy của y lệnh.
- [ ] Đã lưu Máy mức dịch vụ (khác Máy Chỉ định) → giữ nguyên Máy đã lưu, KHÔNG ghi đè.
- [ ] Y lệnh không có Máy ở Chỉ định → `cboMachine` trống như cũ.
- [ ] Sửa lại Máy thực hiện rồi Lưu → ghi vào `HIS_SERE_SERV_EXT.MACHINE_ID`.
- [ ] Bấm "Tủ trực", y lệnh có `EXP_MEST_TEMPLATE_ID` → AssignPrescriptionPK tự fill thuốc + vật tư theo Gói.
- [ ] Bấm "Tủ trực", y lệnh KHÔNG có Gói vật tư → mở form kê đơn tủ trực trống như cũ (không lỗi).

### Validate thời gian PT ↔ VTYT (sau cập nhật)
- [ ] VTYT thiếu INTRUCTION_TIME → FAIL (unconditional).
- [ ] PT thiếu INTRUCTION_TIME → R2 không trigger (cross-check yêu cầu cả hai > 0).
- [ ] VTYT thiếu START_TIME và FINISH_TIME, có INTRUCTION_TIME hợp lệ → PASS.
- [ ] PT thiếu START_TIME → R3, R4 KHÔNG check, các rule khác vẫn áp dụng nếu đủ điều kiện.
- [ ] PT thiếu FINISH_TIME → R6 KHÔNG check.
- [ ] PT có START + FINISH, VTYT.START < PT.START → FAIL (R4).
- [ ] PT có START + FINISH, VTYT.FINISH > PT.FINISH → FAIL (R6).
- [ ] PT.INTRUCTION > VTYT.INTRUCTION (cả hai > 0) → FAIL (R2).
- [ ] VTYT có cả START và FINISH, FINISH < START → FAIL (R5).
- [ ] VTYT chỉ có START, không có FINISH → R5 KHÔNG check.

### Lưu lược đồ vào Mẫu PTTT
- [ ] Chọn ảnh từ thư viện → Lưu mẫu → mẫu có `TEXT_LIB_IDS` trỏ đúng ID thư viện gốc (không tạo bản ghi thư viện trùng mới).
- [ ] Tải ảnh từ máy → Lưu mẫu → tạo bản ghi `HIS_TEXT_LIB` mới (loại ảnh, public trong khoa) và `TEXT_LIB_IDS` chứa ID mới.
- [ ] Không nhập trường nghiệp vụ nào, chỉ có ảnh → vẫn cho lưu mẫu.
- [ ] Không có trường nghiệp vụ và không có ảnh → báo "Không có nội dung lưu mẫu".
- [ ] Tạo thư viện ảnh thất bại → cảnh báo `LuuLuocDoThatBaiKhongTheLuuMau`, KHÔNG tạo mẫu.
- [ ] Chọn mẫu PTTT có lược đồ → ảnh được tải về dịch vụ và `TextLibId` gán đúng; lưu lại mẫu khác dùng lại ID thư viện.
- [ ] Trùng ID ảnh → `TEXT_LIB_IDS` đã loại trùng.

### Chặn kết thúc khi dịch vụ chưa có thuốc, vật tư đi kèm (3353 — mức CHẶN, 22/09/2026)
- [ ] Dịch vụ PTTT tick cờ "Có thuốc, vật tư đi kèm", chưa kê gì → Kết thúc → hộp thông báo **chỉ có nút OK**; bấm OK → y lệnh **KHÔNG** hoàn thành (không gọi `api/HisServiceReq/Finish`).
- [ ] Ngay sau khi bị chặn: dữ liệu kíp mổ / thời gian vừa nhập **vẫn còn** (đã lưu ở `btnSaveClick(true)` trước điểm chặn).
- [ ] Kê thuốc/vật tư gắn đúng dịch vụ (nút **Kê đơn dược** hoặc **Tủ trực** ở màn PTTT) → bấm Kết thúc lại → hoàn thành bình thường.
- [ ] Dịch vụ tick cờ, đã có ≥ 1 thuốc **hoặc** vật tư còn hiệu lực gắn dịch vụ → không bị chặn.
- [ ] Đã kê rồi hủy chỉ định (xóa y lệnh đơn) → Kết thúc → **vẫn bị chặn** như khi chưa kê.
- [ ] Y lệnh PTTT có nhiều dịch vụ cùng tick, đều chưa kê → **một** thông báo liệt kê đủ (mã – tên), chặn cả lần kết thúc đó.
- [ ] Dịch vụ không tick cờ → Kết thúc → không bị chặn, không phát sinh request `api/HisSereServ/Get`.
- [ ] Dịch vụ tick cờ nhưng tick "Không thực hiện" trong y lệnh → không bị chặn vì dịch vụ đó.
- [ ] Ngắt mạng / Backend cũ chưa có cột `IS_REQUIRE_MEDI_MATE` → **KHÔNG chặn**, kết thúc bình thường, log có `LogSystem.Warn` (fail-open).
- [ ] Hộp thông báo **không còn** nút Yes/No — không có đường xác nhận để kết thúc khi còn thiếu; muốn kết thúc mà không kê thì phải bỏ tick cờ trong danh mục dịch vụ.
