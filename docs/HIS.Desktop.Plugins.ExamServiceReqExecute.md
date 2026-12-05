# HIS.Desktop.Plugins.ExamServiceReqExecute — Tài Liệu Module

## 1. Tổng Quan

| Thông tin | Giá trị |
|-----------|---------|
| Plugin ID | HIS.Desktop.Plugins.ExamServiceReqExecute |
| Loại | UC (UserControl) |
| Mục đích | Xử lý yêu cầu khám tại phòng khám (BS nhập DHST, ICD, ICD phụ, kết luận, lý do, kết thúc điều trị, in giấy ra viện/báo tử/chuyển viện) |
| Người tạo | IVT |
| Ngày cập nhật gần nhất | 14/05/2026 |
| Trạng thái | Bảo trì |

## 2. Quy Trình Nghiệp Vụ

### Luồng chính

```
1. Tiếp nhận → Phòng khám → Chọn yêu cầu khám của BN
2. Mở UCExamServiceReqExecute (plugin này)
3. BS nhập: DHST, ICD chính/phụ, kết luận, lý do nhập viện, phương pháp điều trị
4. (Tùy chọn) Tích chọn "Kết thúc điều trị" → mở UC HIS.UC.ExamTreatmentFinish
   - BS chọn Loại ra viện (TREATMENT_END_TYPE): Hẹn / Chuyển / Tử vong / Ra viện / Xin ra viện / Trốn
5. (Mới — 2608) Nếu KQĐT thuộc config MUST_INPUT_SEVERE_ILLNESS_HOME_CODES
   → Plugin mở popup HIS.Desktop.Plugins.HisDeathInfo "Thông tin người bệnh nặng xin về"
   → BS bắt buộc nhập đủ field, lưu vào HIS_SEVERE_ILLNESS_INFO
   → Nếu chưa nhập → chặn commit kết thúc điều trị
6. Bấm Lưu → API HisServiceReq/UpdateExam:
   - Cập nhật HIS_SERVICE_REQ
   - Cập nhật/Tạo HIS_TREATMENT_FINISH nếu có
   - In phiếu phù hợp (hẹn / chuyển / ra viện / báo tử) qua MpsPrinter
```

### Điều kiện nghiệp vụ

- Config `MOS.HIS_SEVERE_ILLNESS_INFO.MUST_INPUT_SEVERE_ILLNESS_HOME_CODES` null/rỗng → giữ luồng cũ 100%, không trigger popup HisDeathInfo mới.
- Config có khai báo mã (vd `"01"`, `"TLN"`) → khi BS chọn Loại ra viện thuộc danh sách (và không phải Tử vong) → bắt buộc nhập popup HisDeathInfo.
- Luồng tử vong cũ (`ID__CHET`) vẫn dùng `frmPopUpSick` trong UC `HIS.UC.ExamTreatmentFinish` — không thay đổi.

## 3. EFMODEL Sử Dụng

| Entity | Loại | Mục đích |
|--------|------|----------|
| HIS_SERVICE_REQ / V_HIS_SERVICE_REQ | Table/View | Yêu cầu khám của BN |
| HIS_TREATMENT / V_HIS_TREATMENT | Table/View | Hồ sơ điều trị |
| HIS_TREATMENT_END_TYPE | Table | Danh mục loại ra viện (CODE → ID) |
| HIS_SERE_SERV | Table | Dịch vụ đã thực hiện |
| HIS_SEVERE_ILLNESS_INFO | Table | (Đọc) Kiểm tra đã có thông tin tử vong/nặng xin về cho treatment |
| HIS_DHST | Table | Dấu hiệu sinh tồn |

## 4. UI Layout

### Sơ đồ giao diện (rút gọn)

```
+------------------------------------------------------------------+
| Thông tin BN (UCPatientHeader)                                   |
+------------------------------------------------------------------+
| [chk Khám bổ sung] [chk Nhập viện] [chk Kết thúc điều trị]      |
+------------------------------------------------------------------+
| Tab Dấu hiệu sinh tồn | ICD | ICD phụ | UC nhập viện | ...      |
+------------------------------------------------------------------+
| Panel ExamTreatmentFinish (HIS.UC.ExamTreatmentFinish)            |
|   cboTreatmentEndType — Loại ra viện                              |
|   cboTreatmentEndTypeExt — Thông tin bổ sung                      |
|   ...                                                             |
+------------------------------------------------------------------+
| [Lưu (Ctrl+S)] [In] [Hủy]                                        |
+------------------------------------------------------------------+
```

### UC sử dụng

| UC | Mục đích |
|----|----------|
| HIS.UC.ExamTreatmentFinish | Chọn loại ra viện + nhập thông tin kết thúc |
| HIS.UC.Icd | ICD chính |
| HIS.UC.SecondaryIcd | ICD phụ |
| HIS.UC.DHST | Dấu hiệu sinh tồn |
| HIS.UC.Hospitalize | Nhập viện |
| HIS.UC.ExamAddition | Khám bổ sung |
| HIS.UC.NextTreatmentInstruction | Hướng điều trị tiếp |

## 5. API Endpoints

| Action | URI | Consumer | Filter/DTO |
|--------|-----|----------|------------|
| Lấy yêu cầu khám | api/HisServiceReq/GetView | MosConsumer | HisServiceReqViewFilter |
| Cập nhật yêu cầu khám | api/HisServiceReq/UpdateExam | MosConsumer | HisServiceReqExamUpdateSDO |
| Lấy thông tin nặng/tử vong | api/HisSevereIllnessInfo/Get | MosConsumer | HisSevereIllnessInfoFilter |
| Lấy sự kiện gây tử vong | api/HisEventsCausesDeath/Get | MosConsumer | HisEventsCausesDeathFilter |

## 6. Dependencies

### Library Plugins

| Library | Mục đích |
|---------|----------|
| HIS.Desktop.Plugins.Library.PrintTreatmentFinish | In giấy ra viện / chuyển viện / hẹn / báo tử |
| HIS.Desktop.Plugins.Library.PrintPrescription | In đơn thuốc |
| HIS.Desktop.Plugins.Library.EmrGenerate | Sinh input ký số EMR |

### Inter-Plugin

| Plugin đích | Khi nào mở | Args truyền |
|-------------|-----------|-------------|
| HIS.Desktop.Plugins.InfomationExecute | Click button "Thông tin xử lý" | treatmentId, dataSelectedToPTDT, DelegateSelectData, Module |
| HIS.Desktop.Plugins.HisDeathInfo | **(2608)** KQĐT thuộc `MUST_INPUT_SEVERE_ILLNESS_HOME_CODES` (không phải `ID__CHET`) | treatmentId, Module |
| HIS.Desktop.Plugins.HisServiceConsult | **(3.1)** Click button "KQ tư vấn DV" (thanh nút dưới); chỉ bật khi y lệnh khám chưa kết thúc (`SERVICE_REQ_STT_ID != ID__HT`) | treatmentId |

## 7. Print

| Loại in | PrintTypeCode | Library | Trigger |
|---------|--------------|---------|---------|
| Giấy ra viện | Mps000008 | PrintTreatmentFinish | KQĐT = Ra viện/Xin ra viện/Trốn |
| Giấy chuyển viện | Mps000010 | PrintTreatmentFinish | KQĐT = Chuyển |
| Giấy hẹn tái khám | Mps000268 | PrintTreatmentFinish | KQĐT = Hẹn |
| Giấy báo tử | Mps000268 | PrintTreatmentFinish | KQĐT = Tử vong |
| Đơn thuốc | Mps000118... | PrintPrescription | Kê đơn |

## 7B. Cấu Hình HIS_CONFIG Liên Quan

| Key | Vai trò | Khi không khai báo |
|-----|--------|--------------------|
| `HIS.Desktop.Plugins.IsCheckSubIcdExceedLimit` | Bật/tắt kiểm tra số ICD phụ ra viện; chế độ chặn ("1") hoặc cảnh báo ("2") | Không kiểm tra |
| `HIS.Desktop.Plugins.IsCheckSubIcdExceedLimit.IcdSubMaxCount` | Ngưỡng tối đa số mã ICD phụ ra viện | Mặc định = **12** |
| `MOS.HIS_SEVERE_ILLNESS_INFO.MUST_INPUT_SEVERE_ILLNESS_HOME_CODES` | Danh sách TREATMENT_END_TYPE_CODE bật popup HisDeathInfo | Không bật popup |
| `HIS.Desktop.Mims.IsCheckPregnancyLactation` | "1" → tab "Thông tin sản khoa" (trước đây "Phân loại phụ nữ") đầy đủ (mang thai, số tháng, tuần tuổi thai, cho con bú) + kê đơn gửi hồ sơ thai sản sang MIMS. Khác "1" → tab chỉ hiện ô "Tuần tuổi thai" (không bắt buộc), không gửi MIMS | Tab chỉ hiện ô "Tuần tuổi thai" (BN nữ) |
| `HIS.Desktop.Plugins.ExamServiceReqExecute.IsKeepIcdWhenUnstart` | (59372) "1" → mở lại y lệnh **khám thêm** (sau Hủy bắt đầu, hoặc đóng tab rồi Xử lý lại) vẫn hiện CĐ chính/phụ/nguyên nhân/YHCT mà **chính y lệnh đó** đã lưu, kể cả khi `IsAutoFillInformationAndIcdExam` khác "1". Không lấy chẩn đoán của hồ sơ/khám chính. Chỉ có tác dụng khi `IsAutoFillInformationAndIcdExam` khác "1" (= "1" thì vốn đã hiện) | Như cũ: khám thêm mở lại trống chẩn đoán khi `IsAutoFillInformationAndIcdExam` khác "1" |

### Giữ chẩn đoán khám thêm khi mở lại (59372)

- **Gốc lỗi**: `LoadDataFromTreatment` (`__InitUC.cs`) và `FillDatatoCDYHCT` (`ExamServiceReqExecuteControl.cs`) bỏ qua toàn bộ việc nạp chẩn đoán khi `IsNotAutoFillExamInfoFromMainExam()` = true (mọi khám thêm khi `IsAutoFillInformationAndIcdExam` khác "1", việc 45721) — chặn cả chẩn đoán phòng khám thêm tự lưu. BE Hủy bắt đầu/Bắt đầu KHÔNG xóa ICD (`HisServiceReqUpdateStart` chỉ UPDATE START_TIME/STT/người xử lý); BE tạo khám thêm KHÔNG chép ICD khám chính (`HisServiceReqExamAddition.ProcessServiceReq`) → ICD có trên y lệnh khám thêm luôn do chính phòng đó lưu.
- **Sửa**: key = "1" và nhánh trên bị chặn → nạp `HisServiceReqView.ICD_CODE/NAME`, `ICD_CAUSE_*`, `ICD_SUB_CODE/ICD_TEXT` (qua `LoadDataToIcdSub`, đã ưu tiên y lệnh khi y lệnh có ICD) và `TRADITIONAL_ICD_*` của y lệnh; KHÔNG fallback sang `treatment` (hồ sơ giữ ICD khám chính). Key đọc ở đầu `LoadConfig` (khối đọc sớm) để không bị bỏ qua khi một key phía sau ném lỗi.
- **Không đổi**: các ô khám (khám toàn thân, bộ phận...), Hướng điều trị của khám thêm vẫn theo `IsAutoFillInformationAndIcdExam` (BE chép các ô này từ khám chính khi tạo khám thêm nên không phân biệt được của phòng nào). Khám chính, và khi `IsAutoFillInformationAndIcdExam` = "1": giữ nguyên.

### Chi tiết kiểm tra số ICD phụ ra viện (PTTK 4.1.2)

- **Plugin**: `HIS.Desktop.Plugins.ExamServiceReqExecute`
- **Path / Phạm vi áp dụng**: chỉ kiểm tra ICD phụ **ra viện** do `HIS.UC.ExamTreatmentFinish` nhập. **KHÔNG** kiểm tra ICD phụ của phần khám.
- **Thay đổi**: Thêm đọc cấu hình `IcdSubMaxCount`; thay hằng số 12 bằng ngưỡng động cho kiểm tra ICD phụ ra viện.
- **Vị trí code**: `ExamServiceReqExecuteControl.cs` → `ValidIcdLen()` (~dòng 3905), gọi từ `ExamServiceReqExecuteControl__Process.cs:1340` ngay sau `treatmentFinishProcessor.Validate(...)`.
- **Thay đổi giao diện**: Không thay đổi giao diện.

#### Thay đổi xử lý

| Bước | Điều kiện | Hành vi |
|------|-----------|---------|
| 1 | `IsCheckSubIcdExceedLimit` không phải "1" hoặc "2" | Bỏ qua kiểm tra, tiếp tục lưu bình thường |
| 2 | Đọc `IcdSubMaxCount` | Số nguyên dương hợp lệ → ngưỡng = giá trị đó; ngược lại → ngưỡng = **12** |
| 3 | Số ICD phụ ra viện ≤ ngưỡng | Tiếp tục lưu bình thường |
| 4a | Số ICD phụ ra viện > ngưỡng và `IsCheckSubIcdExceedLimit` = "1" | XtraMessageBox icon Warning, chỉ nút OK → chặn lưu |
| 4b | Số ICD phụ ra viện > ngưỡng và `IsCheckSubIcdExceedLimit` = "2" | XtraMessageBox icon Question, nút Yes/No: "Chẩn đoán phụ ra viện vượt quá {N} mã. Bạn có muốn tiếp tục?" |
| 4b-i | Người dùng chọn "Có" | Tiếp tục lưu |
| 4b-ii | Người dùng chọn "Không" | Hủy lưu, giữ nguyên màn hình |

- **Source ICD phụ ra viện**: `treatmentFinishProcessor.GetValue(ucTreatmentFinish)` trả về `ExamTreatmentFinishResult.TreatmentFinishSDO`. Lấy chuỗi ICD phụ theo thứ tự ưu tiên (lấy field đầu tiên không rỗng):
  1. `ShowIcdText` — chuỗi ICD phụ hiển thị trên giấy ra viện, do user nhập qua popup `frmICDInformation` ("Thông tin chuẩn đoán hiển thị trên giấy ra viện"). **Đây là nguồn chính** vì là dữ liệu thực sự in lên giấy ra viện của BN.
  2. `ShowIcdSubCode` — fallback khi popup chỉ chọn mã ICD mà không có text tổng hợp.
  3. `IcdSubCode` — legacy field, đa số case = null, giữ làm fallback cuối cho tương thích.
- Tách theo `icdSeparators` (`;`) → đếm số phần tử không rỗng → so với ngưỡng.
- Message dùng resource đa ngôn ngữ (vi/en/my): `Plugin_ExamServiceReqExecute__ChanDoanPhuRaVienVuotQuaSoLuongChan` (chặn) / `Plugin_ExamServiceReqExecute__ChanDoanPhuRaVienVuotQuaSoLuongCanhBao` (cảnh báo). Format `{0}` = ngưỡng động.
- MessageBox dùng `DevExpress.XtraEditors.XtraMessageBox` với `MessageBoxIcon.Warning` (chặn) / `MessageBoxIcon.Question` (cảnh báo) — đồng bộ skin với toàn bộ HIS Desktop.

## 7C. Cảnh báo ICD chính là bệnh mãn tính khi kết thúc điều trị (55058)

- **Phạm vi**: chỉ nút "Lưu và kết thúc" (`btnSaveFinish`) khi tích "Kết thúc điều trị" — đi qua `ProcessTreatmentFinish` (`ExamServiceReqExecuteControl__Process.cs`). Plugin `TreatmentFinish` độc lập KHÔNG đổi.
- **Điều kiện cảnh báo**: ô "Mãn tính" (`chkChronic` trong `HIS.UC.ExamTreatmentFinish`) đang hiện + cho tích (`UCExamTreatmentFinish.IsChronicEditable` — config `MOS.HIS_TREATMENT.FINISH.CHRONIC_CHANGE_TREATMENT_TYPE_OPTION` = 1, hồ sơ chưa kết thúc) **và** chưa tích **và** ICD chính gửi backend (`TreatmentFinishSDO.IcdCode`) có `HIS_ICD.IS_CHRONIC = 1` trong `currentIcds` (ICD active, không YHCT).
- **Hành vi**: `XtraMessageBox` Yes/No (tiêu đề "Cảnh báo"): "Mã bệnh chính {mã - tên} là bệnh mãn tính nhưng hồ sơ chưa được tích "Mãn tính". Bạn có muốn tiếp tục kết thúc điều trị không?" → **Có**: lưu tiếp; **Không**: `ProcessTreatmentFinish` trả false (không gọi API) + `UCExamTreatmentFinish.FocusChronic()`.
- **Không tự tích** ô Mãn tính: tích sẽ gọi ngay `api/HisTreatment/SetChronic` — phải là thao tác của BS.
- **Chỉ xét ICD chính**, không xét ICD phụ. Không có config bật/tắt riêng — có hiệu lực khi danh mục ICD có mã được đánh dấu (plugin `HisIcd`).
- **Tương thích EFMODEL cũ**: đọc `IS_CHRONIC` qua `PropertyInfo` cache (`typeof(HIS_ICD).GetProperty("IS_CHRONIC")`), KHÔNG tham chiếu trực tiếp → build được với `lib/MOS/MOS.EFMODEL.dll` hiện tại; runtime chưa có cột thì cảnh báo tự tắt (log Warn 1 lần), không ảnh hưởng kết thúc điều trị. Khi EFMODEL chính thức có cột có thể đổi về truy cập trực tiếp.
- **Files**: `ExamServiceReqExecuteControl__CheckChronicIcd.cs` (MỚI — `CheckChronicMainIcd`, `FindChronicIcd`), `ExamServiceReqExecuteControl__Process.cs` (gọi cuối khối `chkTreatmentFinish.Checked` trong `ProcessTreatmentFinish`), `Resources/Message.Lang.{vi,en,my}.resx` + `ResourceMessage.cs` (`IcdChinhLaBenhManTinhChuaTichManTinh`), UC `HIS.UC.ExamTreatmentFinish/Run/UCTreatmentFinish.cs` (+`IsChronicEditable`, +`FocusChronic()`).

## 8. Changelog

| Ngày | Người sửa | Mô tả thay đổi |
|------|-----------|-----------------|
| 21/10/2026 | dangth2 | **59372 (BV HAGL) Giữ chẩn đoán khi hủy bắt đầu ở phòng khám thêm** — Key mới `HIS.Desktop.Plugins.ExamServiceReqExecute.IsKeepIcdWhenUnstart` (mặc định tắt). Bật = 1: mở lại khám thêm hiện CĐ chính/phụ/nguyên nhân/YHCT của chính y lệnh dù `IsAutoFillInformationAndIcdExam` khác 1; không lấy chẩn đoán hồ sơ/khám chính. Chi tiết §7B. Files: `Config/HisConfigCFG.cs` (+`IsKeepIcdWhenUnstart`, đọc ở khối đọc sớm), `ExamServiceReqExecuteControl__InitUC.cs` (`LoadDataFromTreatment` thêm nhánh else-if), `ExamServiceReqExecuteControl.cs` (`FillDatatoCDYHCT` bỏ nhánh hồ sơ khi chỉ lấy của y lệnh). SQL key: `PTTK/59372 - SQL them key giu chan doan khi huy bat dau.sql`. |
| 15/10/2026 | vuongnd | **MIMS — Đổi tên tab "Phân loại phụ nữ" thành "Thông tin sản khoa"** (en: "Obstetric information"). Chỉ đổi caption, không đổi logic. Files: `Resources/Lang.{vi,en}.resx` (key `ExamServiceReqExecuteControl.xtraTabPageWomanClassify.Text`), `ExamServiceReqExecuteControl__WomanClassify.cs` (giá trị mặc định khi thiếu key, dùng cho bản `my`). |
| 10/10/2026 | vuongnd | **MIMS — Tab "Phân loại phụ nữ" hiển thị cả khi key `HIS.Desktop.Mims.IsCheckPregnancyLactation` không thiết lập / khác 1** — Trước đây tab chỉ tạo khi key = 1. Nay BN nữ luôn có tab: key = 1 giữ nguyên toàn bộ hành vi cũ; key khác 1 (`isWomanClassifyWeekOnly`) chỉ add ô "Tuần tuổi thai" (dời lên dòng đầu, luôn enable), các control khác vẫn tạo nhưng không add lên tab. Ô tuần KHÔNG bắt buộc (0 = không nhập), chỉ chặn giá trị gõ tay ngoài 0..42. Lưu qua `SaveWomanClassifyWeekOnly()`: chỉ ghi `PREGNANT_WEEK`, các trường ẩn giữ nguyên giá trị DB; tuần > 0 → `IS_PREGNANT = 1`, bỏ cho con bú; dirty-check chỉ so tuần. Kê đơn (AssignPrescription*) vẫn so `!= "1"` nên không gửi hồ sơ thai sản sang MIMS khi key khác 1 — không sửa. Files: `ExamServiceReqExecuteControl__WomanClassify.cs`. |
| 28/09/2026 | khainq | **55058 Cảnh báo ICD chính là bệnh mãn tính** — Khi BS phòng khám "Lưu và kết thúc" mà ICD chính có `HIS_ICD.IS_CHRONIC = 1` nhưng chưa tích "Mãn tính" (ô đang hiện, cho tích) → hỏi Yes/No; No → không lưu, focus ô Mãn tính. Chi tiết §7C. Files: `ExamServiceReqExecuteControl__CheckChronicIcd.cs` (MỚI), `__Process.cs`, `Resources/Message.Lang.{vi,en,my}.resx` + `ResourceMessage.cs`; UC `HIS.UC.ExamTreatmentFinish` (+`IsChronicEditable`, +`FocusChronic()`). Phụ thuộc cột mới `HIS_ICD.IS_CHRONIC` (`docs/SQL_55058_HisIcd_IsChronic.sql`) + MOS.EFMODEL mới. |
| 03/09/2026 | khainq | **MIMS — Tab "Phân loại phụ nữ": bổ sung trường "Tuần tuổi thai"** — Thêm `spinMimsPregnantWeek` (0..42) ngay dưới "Mang thai bao nhiêu tháng", xử lý đồng bộ với số tháng: enable/clear theo `chkMimsPregnant`, fill từ DB, dirty-check, validate BẮT BUỘC 1..42 khi tick mang thai (`ValidWomanClassify()`), lưu vào cột mới `HIS_MIMS_PATIENT_PROFILE.PREGNANT_WEEK`. Khối control "cho con bú" dịch xuống 32px. Request MIMS sinh thêm `<Pregnancy><Week>` khi có giá trị (song song `<Month>`). Files: `ExamServiceReqExecuteControl__WomanClassify.cs`, `Resources/Lang.{vi,en}.resx`, `HIS.Desktop.MIMS.Integration/Models/MimsPatientProfileRecord.cs`, `Models/MimsPatientProfile.cs`, `Core/MimsPatientProfileWorker.cs`, `Core/MimsRequestBuilder.cs`, `docs/SQL_HisMimsPatientProfile_PregnantWeek.sql` (MỚI). Lưu ý: cần DBA chạy SQL thêm cột + BE bổ sung `PREGNANT_WEEK` vào MOS.EFMODEL/SDO `HIS_MIMS_PATIENT_PROFILE` thì giá trị mới persist được. |
| 06/08/2026 | anhnh2 | **PT-53438 Chặn hẹn khám khi bệnh án ngoại trú quá 1 năm** (áp dụng gián tiếp — sửa ở UC `HIS.UC.ExamTreatmentFinish`, plugin này KHÔNG đổi code). Khi bác sĩ xử trí "Hẹn khám", màn hình hẹn khám của khối kết thúc khám kiểm tra thời hạn bệnh án ngoại trú trước mọi cảnh báo hiện có; quá 1 năm → chặn, hiển thị "Bệnh nhân đã hết thời gian hẹn khám trong năm, không được phép hẹn khám". Bật/tắt bằng cấu hình toàn viện `MOS.HIS_TREATMENT.IS_BLOCK_APPOINTMENT_WHEN_OUT_PATIENT_MEDI_RECORD_OVER_ONE_YEAR` (`1` = chặn). Luồng này KHÔNG phát sinh API mới — bệnh án lấy từ `TreatmentFinishInitADO.MediRecord` mà plugin đã nạp sẵn (`LoadMediRecord()`). Files (UC): `Base/AppointmentMediRecordExpiryWorker.cs` (mới), `EndTypeForm/FormAppointment.cs`, `Config/HisConfig.cs`, `Run/UCTreatmentFinish.cs`, `GetValue/UCTreatmentFinish__GetValue.cs`, `Resources/Lang.{vi,en,my}.resx` + `ResourceMessage.cs`. |
| 29/07/2026 | nampp | **MIMS — Tab "Phân loại phụ nữ"** (Drug Pregnancy/Lactation) — Tab mới tạo RUNTIME trên `xtraTabControlInfo` (cạnh "Chống chỉ định"), chỉ hiện khi config `HIS.Desktop.Mims.IsCheckPregnancyLactation` = 1 và BN nữ (`treatment.TDL_PATIENT_GENDER_ID == HIS_GENDER.ID__FEMALE`). Controls: CheckEdit "Phụ nữ mang thai" + SpinEdit số tháng (1-9, BẮT BUỘC khi tick — `ValidWomanClassify()` chặn lưu ở nút Lưu và Lưu & Kết thúc) / CheckEdit "Phụ nữ cho con bú" + SpinEdit số tháng. Load async từ `HIS_MIMS_PATIENT_PROFILE` theo `PATIENT_ID` (`MimsPatientProfileWorker.GetByPatientId`); lưu qua `SaveWomanClassify()` SAU khi ExamUpdate thành công tại 3 luồng (btnSave / SaveExamServiceReq / auto-save trước khi mở chức năng khác); dirty-check — không đổi thì KHÔNG gọi API; 1 bản ghi active/BN, update tại chỗ (khám 100 lần vẫn 1 bản ghi). Files: `ExamServiceReqExecuteControl__WomanClassify.cs` (MỚI), `ExamServiceReqExecuteControl.cs`, `__Process.cs`, `Config/HisConfigCFG.cs` (`IsCheckMimsPregnancyLactation`), `_Dispose.cs`, `Resources/Lang.{vi,en}.resx`, csproj (+ ref `HIS.Desktop.MIMS.Integration`). Lưu ý: API `api/HisMimsPatientProfile/*` do BE làm (chưa có → load/save chỉ log Warn, KHÔNG ảnh hưởng lưu khám). |
| 14/05/2026 | dangth2 | **2608** Bổ sung trigger popup `HIS.Desktop.Plugins.HisDeathInfo` "Thông tin người bệnh nặng xin về" khi BS chọn Loại ra viện thuộc config `MOS.HIS_SEVERE_ILLNESS_INFO.MUST_INPUT_SEVERE_ILLNESS_HOME_CODES`. Files: `Config/HisConfigCFG.cs` (thêm `MustInputSevereIllnessHomeCodes`), `Base/SevereIllnessHomeWorker.cs` (mới), `ExamServiceReqExecuteControl__Process.cs` (chèn check trong `ProcessTreatmentFinish`), `Resources/Message.Lang.{vi,en,my}.resx` + `ResourceMessage.cs` (`ChuaNhapThongTinBenhNangXinVe`). |
| 27/05/2026 | phuongnm | **3.1** Thêm button "KQ tư vấn DV" vào thanh nút chức năng dưới màn hình xử lý khám (`lciServiceConsult` / `btnServiceConsult`, đặt cạnh "Tạo vỏ bệnh án"). Disable khi y lệnh khám đã kết thúc (`SERVICE_REQ_STT_ID == ID__HT`) — xử lý trong `EnableButtonByServiceReq`. Click mở plugin `HIS.Desktop.Plugins.HisServiceConsult` truyền `treatmentId` (mẫu inter-plugin như `btnBedRoomIn_Click`). Files: `ExamServiceReqExecuteControl.designer.cs`, `ExamServiceReqExecuteControl.cs` (`btnServiceConsult_Click`), `ExamServiceReqExecuteControl__Load.cs` (`EnableButtonByServiceReq`), `ExamServiceReqExecuteControl__InitLanguage.cs`, `ExamServiceReqExecuteControl_Dispose.cs`, `Resources/Lang.{vi,en,my}.resx` (`btnServiceConsult.Text`). |
| 16/05/2026 | tuanln | **PTTK 4.1.2** Thay hằng số 12 bằng ngưỡng động `IcdSubMaxCount` cho kiểm tra số ICD phụ ra viện. Chỉ kiểm tra ICD phụ ra viện ở `HIS.UC.ExamTreatmentFinish` (bỏ kiểm tra ICD phụ phần khám). Đọc qua `HisConfigCFG.IsCheckSubIcdExceedLimit` + `HisConfigCFG.IcdSubMaxCount` (mặc định 12). Source data đọc theo thứ tự ưu tiên: `ShowIcdText` → `ShowIcdSubCode` → `IcdSubCode` (đúng dữ liệu in trên giấy ra viện). Message chuyển sang resource đa ngôn ngữ, MessageBox dùng `XtraMessageBox` với icon Warning/Question. Files: `Config/HisConfigCFG.cs`, `ExamServiceReqExecuteControl.cs` (`ValidIcdLen()`), `Resources/Message.Lang.{vi,en,my}.resx` + `ResourceMessage.cs` (`ChanDoanPhuRaVienVuotQuaSoLuongChan` / `...CanhBao`). |
| 30/11/2026 | DANGTH | TN-101 (V+ 63007, tài liệu 3688): tích Kết thúc điều trị tại màn khám, khóa HIS.Desktop.Plugins.TreatmentFinish.CheckRequireMachineOption = 1 thì chặn khi còn dịch vụ bật "Bắt buộc có máy cận lâm sàng" chưa có máy. |

## 9. Test Cases

### Giữ chẩn đoán khám thêm (59372) — viện để `IsAutoFillInformationAndIcdExam` khác 1

- [ ] Key `IsKeepIcdWhenUnstart` trống/0: khám thêm lưu ICD → Hủy bắt đầu → Xử lý lại → ô chẩn đoán trống (như cũ).
- [ ] Key = 1: như trên → hiện đúng CĐ chính, CĐ phụ, nguyên nhân ngoài, CĐ YHCT đã lưu ở phòng khám thêm (tên sửa tay giữ nguyên, ô "Sửa" tích).
- [ ] Key = 1, đóng tab khám thêm rồi Xử lý lại (không hủy bắt đầu): vẫn hiện chẩn đoán đã lưu.
- [ ] Key = 1, khám thêm chưa lưu chẩn đoán lần nào: ô chẩn đoán trống, KHÔNG lấy chẩn đoán khám chính.
- [ ] Key = 1: khám chính, và viện `IsAutoFillInformationAndIcdExam` = 1: như cũ.

### Luồng cũ (giữ nguyên 100%)

- [ ] Config `MUST_INPUT_SEVERE_ILLNESS_HOME_CODES` null/rỗng → BS chọn bất kỳ KQĐT (kể cả "Ra viện") → KHÔNG hiện popup HisDeathInfo mới.
- [ ] Chọn KQĐT = Tử vong → popup cũ `frmPopUpSick` vẫn hoạt động bình thường.
- [ ] Chọn KQĐT = Chuyển viện → `FormTransfer` mở như cũ.
- [ ] Chọn KQĐT = Hẹn → `FormAppointment` mở như cũ.

### Luồng mới (2608)

- [ ] Config = `"01"` (mã Ra viện). BS chọn "Ra viện" → bấm Lưu → popup HisDeathInfo mở.
- [ ] Trong popup, BS bấm Cancel/đóng (chưa lưu HIS_SEVERE_ILLNESS_INFO) → MessageBox "Bạn chưa nhập đầy đủ thông tin Người bệnh nặng xin về" → chặn commit.
- [ ] Trong popup, BS điền + bấm Lưu → API CreateOrUpdate thành công → đóng popup → commit kết thúc điều trị tiếp tục thành công.
- [ ] Config = `"01,TLN"` (nhiều mã). BS chọn "Xin ra viện" (CODE = TLN) → popup mở.
- [ ] Config = `"01"`. BS chọn "Chuyển viện" → KHÔNG hiện popup HisDeathInfo (giữ luồng cũ FormTransfer).
- [ ] BS chọn "Tử vong" + config có "TUVONG" → KHÔNG hiện popup HisDeathInfo (vì check `ID__CHET` ưu tiên trước).

### Edge cases

- [ ] Treatment chưa có HIS_SEVERE_ILLNESS_INFO → popup mở.
- [ ] Treatment đã có HIS_SEVERE_ILLNESS_INFO → `HasValidSevereIllnessInfo` trả true → KHÔNG mở popup, cho commit.
- [ ] API HisSevereIllnessInfo/Get lỗi → chặn commit để an toàn (log Warn).

### PTTK 4.1.2 — Kiểm tra số ICD phụ ra viện

- [ ] Không khai `IsCheckSubIcdExceedLimit` → kết thúc khám với 20 ICD phụ ra viện → lưu thành công, không cảnh báo.
- [ ] `IsCheckSubIcdExceedLimit = "1"`, không khai `IcdSubMaxCount` → nhập 13 ICD phụ ra viện → XtraMessageBox icon Warning "Chẩn đoán phụ ra viện vượt quá 12 mã. Vui lòng kiểm tra lại" → chặn lưu.
- [ ] `IsCheckSubIcdExceedLimit = "1"`, `IcdSubMaxCount = "5"` → nhập 6 ICD phụ ra viện → chặn lưu với ngưỡng 5.
- [ ] `IsCheckSubIcdExceedLimit = "1"`, `IcdSubMaxCount = "5"` → nhập đúng 5 ICD → lưu OK (≤ ngưỡng).
- [ ] `IsCheckSubIcdExceedLimit = "1"`, `IcdSubMaxCount = "abc"` → ngưỡng fallback về 12; nhập 12 ICD → lưu được; nhập 13 ICD → chặn.
- [ ] `IsCheckSubIcdExceedLimit = "2"`, `IcdSubMaxCount = "10"` → nhập 11 ICD → XtraMessageBox icon Question Yes/No "Chẩn đoán phụ ra viện vượt quá 10 mã. Bạn có muốn tiếp tục?" → Yes → lưu / No → giữ form.
- [ ] `IsCheckSubIcdExceedLimit = "1"` → nhập **chẩn đoán phụ phần khám** vượt 12 mã, nhưng ICD phụ ra viện ≤ 12 → KHÔNG cảnh báo (đã bỏ kiểm tra phần khám).
- [ ] Đổi ngôn ngữ sang English → MessageBox hiển thị "The number of discharge sub-diagnoses exceeds N. Please check again" / "...Do you want to continue?".
- [ ] User nhập ICD phụ ra viện qua popup `frmICDInformation` → đếm từ `ShowIcdText` (không phải `IcdSubCode` legacy).

### 55058 — Cảnh báo ICD chính mãn tính

- [ ] ICD I10 `IS_CHRONIC=1`, config mãn tính = 1, không tích Mãn tính → Lưu và kết thúc → hiện Yes/No.
- [ ] Chọn Có → kết thúc điều trị thành công.
- [ ] Chọn Không → không lưu, focus ô "Mãn tính"; tích Mãn tính + nhập CLS/PP điều trị → lưu không cảnh báo.
- [ ] Đã tích Mãn tính → không cảnh báo.
- [ ] Chỉ ICD phụ mãn tính → không cảnh báo.
- [ ] Config mãn tính = 0 (ô ẩn) / hồ sơ đã kết thúc (ô khóa) → không cảnh báo.
- [ ] Nút "Lưu" (không kết thúc) → không cảnh báo.
- [ ] Runtime MOS.EFMODEL cũ (chưa có `HIS_ICD.IS_CHRONIC`) → không cảnh báo, kết thúc điều trị bình thường, log Warn 1 lần.
- [ ] Ngôn ngữ English → message tiếng Anh.
