using DevExpress.XtraEditors;
using HIS.Desktop.ApiConsumer;
using HIS.Desktop.LocalStorage.BackendData;
using HIS.Desktop.LocalStorage.LocalData;
using HIS.Desktop.LocalStorage.HisConfig;
using HIS.Desktop.LibraryMessage;
using HIS.Desktop.Common;
using HIS.Desktop.Plugins.SurgServiceReqExecute2.ADO;
using HIS.Desktop.Utilities;
using HIS.Desktop.Utility;
using Inventec.Common.Adapter;
using Inventec.Core;
using Inventec.Desktop.Common.Message;
using MOS.EFMODEL.DataModels;
using MOS.Filter;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace HIS.Desktop.Plugins.SurgServiceReqExecute2
{
    public partial class UCSurgServiceReqExecute2 : HIS.Desktop.Utility.UserControlBase
    {
        internal V_HIS_SERE_SERV_PTTT currentSereServPttt_v45072 { get; set; }
        internal HIS_SERE_SERV_EXT currentSereServExt_v45072 { get; set; }

        private void Wire45072Events()
        {
            try
            {
                if (cboPtttTemp_v45072 != null)
                {
                    cboPtttTemp_v45072.EditValueChanged += CboPtttTemp_v45072_EditValueChanged;
                    cboPtttTemp_v45072.ButtonClick += CboPtttTemp_v45072_ButtonClick;
                }
                if (cboEmotionLess_v45072 != null)
                    cboEmotionLess_v45072.ButtonClick += CboEmotionLess_v45072_ButtonClick;
                if (cboMachine_v45072 != null)
                    cboMachine_v45072.ButtonClick += CboMachine_v45072_ButtonClick;
                if (btnSavePtttTemp_v45072 != null)
                    btnSavePtttTemp_v45072.Click += BtnSavePtttTemp_v45072_Click;
                if (btnDanhSachYLenh_v45072 != null)
                    btnDanhSachYLenh_v45072.Click += BtnDanhSachYLenh_v45072_Click;
                if (chkKT_v45072 != null)
                    chkKT_v45072.CheckedChanged += ChkKT_v45072_CheckedChanged;
                if (spnTimeProcess_v45072 != null)
                    spnTimeProcess_v45072.EditValueChanged += SpnTimeProcess_v45072_EditValueChanged;
                if (dteStart != null)
                    dteStart.EditValueChanged += DteStart_v45072_EditValueChanged;

                if (gridView1 != null)
                {
                    gridView1.CustomUnboundColumnData += GridView1_CustomUnbound_v45072;
                    // Footer Tổng BN/DV đồng bộ với filter cột (đếm dòng hiển thị)
                    gridView1.ColumnFilterChanged += gridView1_ColumnFilterChanged_v45072;
                }
                // Ghi chú BSCĐ -> Mô tả: copy khi rời ô (nếu Mô tả còn trống)
                if (txtInstructionNote_v45072 != null)
                    txtInstructionNote_v45072.Leave += TxtInstructionNote_v45072_Leave;
                WirePopupMenu_v45072();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }


        /// <summary>Ghi chú BSCĐ -> Mô tả: khi rời ô, nếu Mô tả còn trống thì lấy nội dung Ghi chú BSCĐ.</summary>
        private void TxtInstructionNote_v45072_Leave(object sender, EventArgs e)
        {
            try
            {
                if (txtDescription_v45072 != null
                    && string.IsNullOrWhiteSpace(txtDescription_v45072.Text)
                    && txtInstructionNote_v45072 != null
                    && !string.IsNullOrWhiteSpace(txtInstructionNote_v45072.Text))
                {
                    txtDescription_v45072.Text = txtInstructionNote_v45072.Text;
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private bool isSyncingEmotionLess_v45072 = false;

        private void CboEmotionLess_v45072_SyncCode(object sender, EventArgs e)
        {
            if (isSyncingEmotionLess_v45072) return;
            try
            {
                isSyncingEmotionLess_v45072 = true;
                if (cboEmotionLess_v45072 == null || txtEmotionLessCode_v45072 == null) return;
                if (cboEmotionLess_v45072.EditValue == null)
                {
                    txtEmotionLessCode_v45072.Text = string.Empty;
                    return;
                }
                long emoId;
                if (!long.TryParse(cboEmotionLess_v45072.EditValue.ToString(), out emoId)) return;
                var emo = BackendDataWorker.Get<HIS_EMOTIONLESS_METHOD>()
                    .FirstOrDefault(o => o.ID == emoId);
                txtEmotionLessCode_v45072.Text = emo != null ? emo.EMOTIONLESS_METHOD_CODE : string.Empty;
            }
            catch (Exception ex) { Inventec.Common.Logging.LogSystem.Warn(ex); }
            finally { isSyncingEmotionLess_v45072 = false; }
        }

        private void TxtEmotionLessCode_v45072_SyncCombo(object sender, EventArgs e)
        {
            if (isSyncingEmotionLess_v45072) return;
            try
            {
                isSyncingEmotionLess_v45072 = true;
                if (txtEmotionLessCode_v45072 == null || cboEmotionLess_v45072 == null) return;
                var code = (txtEmotionLessCode_v45072.Text ?? string.Empty).Trim();
                if (string.IsNullOrEmpty(code))
                {
                    cboEmotionLess_v45072.EditValue = null;
                    return;
                }
                var emo = BackendDataWorker.Get<HIS_EMOTIONLESS_METHOD>()
                    .FirstOrDefault(o => o.EMOTIONLESS_METHOD_CODE != null
                                      && o.EMOTIONLESS_METHOD_CODE.Equals(code, StringComparison.OrdinalIgnoreCase));
                cboEmotionLess_v45072.EditValue = emo != null ? (object)emo.ID : null;
            }
            catch (Exception ex) { Inventec.Common.Logging.LogSystem.Warn(ex); }
            finally { isSyncingEmotionLess_v45072 = false; }
        }

        private bool isExtendedCombosInited_v45072 = false;

        private void EnsureExtendedCombosInited_v45072()
        {
            try
            {
                if (isExtendedCombosInited_v45072) return;
                isExtendedCombosInited_v45072 = true;
                InitLookupCombos_v45072();
            }
            catch (Exception ex)
            {
                isExtendedCombosInited_v45072 = false;
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void PreloadIcdCatalogs_v45072()
        {
            try
            {
                var icd = BackendDataWorker.Get<HIS_ICD>();
                var icdCm = BackendDataWorker.Get<HIS_ICD_CM>();
                var emo = BackendDataWorker.Get<HIS_EMOTIONLESS_METHOD>();
                var machine = BackendDataWorker.Get<HIS_MACHINE>();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void InitLookupCombos_v45072()
        {
            try
            {
                if (cboEmotionLess_v45072 != null)
                {
                    var emoList = BackendDataWorker.Get<HIS_EMOTIONLESS_METHOD>()
                        .Where(o => o.IS_ACTIVE == IMSys.DbConfig.HIS_RS.COMMON.IS_ACTIVE__TRUE
                                 && (o.IS_FIRST == 1 || (o.IS_FIRST != 1 && o.IS_SECOND != 1)))
                        .OrderBy(o => o.EMOTIONLESS_METHOD_CODE)
                        .ToList();
                    cboEmotionLess_v45072.Properties.DataSource = emoList;
                    cboEmotionLess_v45072.Properties.DisplayMember = "EMOTIONLESS_METHOD_NAME";
                    cboEmotionLess_v45072.Properties.ValueMember = "ID";
                    cboEmotionLess_v45072.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.Standard;
                    // Lọc theo chuỗi con bất kỳ (gõ 1 từ giữa tên vẫn ra) — GridLookUpEdit + PopupFilterMode.Contains.
                    // KHÔNG dùng SearchMode.AutoFilter vì AutoFilter + AutoSearchColumnIndex nuốt ký tự đầu ("Máy" -> "áy").
                    cboEmotionLess_v45072.Properties.PopupFilterMode = DevExpress.XtraEditors.PopupFilterMode.Contains;
                    cboEmotionLess_v45072.Properties.ImmediatePopup = true;
                    // Cho phép trạng thái rỗng — nếu không, khi rời control editor coi rỗng là không hợp lệ và khôi phục giá trị cũ
                    cboEmotionLess_v45072.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
                    cboEmotionLess_v45072.Properties.PopupFormSize = new System.Drawing.Size(350, 300);
                    cboEmotionLess_v45072.Properties.View.Columns.Clear();
                    DevExpress.XtraGrid.Columns.GridColumn emoCol1 = cboEmotionLess_v45072.Properties.View.Columns.AddField("EMOTIONLESS_METHOD_CODE");
                    emoCol1.Caption = "Mã"; emoCol1.Visible = true; emoCol1.VisibleIndex = 0; emoCol1.Width = 80;
                    DevExpress.XtraGrid.Columns.GridColumn emoCol2 = cboEmotionLess_v45072.Properties.View.Columns.AddField("EMOTIONLESS_METHOD_NAME");
                    emoCol2.Caption = "Tên"; emoCol2.Visible = true; emoCol2.VisibleIndex = 1; emoCol2.Width = 250;
                    cboEmotionLess_v45072.Properties.View.OptionsView.ShowColumnHeaders = true;

                    cboEmotionLess_v45072.EditValueChanged += CboEmotionLess_v45072_SyncCode;
                    if (txtEmotionLessCode_v45072 != null)
                        txtEmotionLessCode_v45072.EditValueChanged += TxtEmotionLessCode_v45072_SyncCombo;
                }

                if (cboMachine_v45072 != null)
                {
                    cboMachine_v45072.Properties.DisplayMember = "MACHINE_NAME";
                    cboMachine_v45072.Properties.ValueMember = "ID";
                    cboMachine_v45072.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.Standard;
                    // Giống bản gốc: cho phép null + tắt autocomplete -> khi xóa máy, EditValue commit null
                    // dứt điểm, không tự dò lại text về máy cũ.
                    cboMachine_v45072.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
                    cboMachine_v45072.Properties.AutoComplete = false;
                    // Lọc theo chuỗi con bất kỳ: "Máy điện châm" gõ "Máy"/"điện"/"châm" đều ra.
                    cboMachine_v45072.Properties.PopupFilterMode = DevExpress.XtraEditors.PopupFilterMode.Contains;
                    cboMachine_v45072.Properties.ImmediatePopup = true;
                    // Cho phép trạng thái rỗng — nếu không, khi rời control editor coi rỗng là không hợp lệ và khôi phục giá trị cũ
                    cboMachine_v45072.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
                    cboMachine_v45072.Properties.PopupFormSize = new System.Drawing.Size(420, 300);
                    cboMachine_v45072.Properties.View.Columns.Clear();
                    DevExpress.XtraGrid.Columns.GridColumn mcCol1 = cboMachine_v45072.Properties.View.Columns.AddField("MACHINE_CODE");
                    mcCol1.Caption = "Mã"; mcCol1.Visible = true; mcCol1.VisibleIndex = 0; mcCol1.Width = 100;
                    DevExpress.XtraGrid.Columns.GridColumn mcCol2 = cboMachine_v45072.Properties.View.Columns.AddField("MACHINE_NAME");
                    mcCol2.Caption = "Tên"; mcCol2.Visible = true; mcCol2.VisibleIndex = 1; mcCol2.Width = 300;
                    cboMachine_v45072.Properties.View.OptionsView.ShowColumnHeaders = true;

                    // Cho phép tích chọn NHIỀU máy: mỗi dòng có một ô tích, tích xong danh sách vẫn mở
                    cboMachine_v45072.Properties.View.OptionsSelection.MultiSelect = true;
                    cboMachine_v45072.Properties.View.OptionsSelection.MultiSelectMode =
                        DevExpress.XtraGrid.Views.Grid.GridMultiSelectMode.CheckBoxRowSelect;
                    cboMachine_v45072.Properties.View.OptionsSelection.ShowCheckBoxSelectorInColumnHeader =
                        DevExpress.Utils.DefaultBoolean.True;
                    cboMachine_v45072.Popup += CboMachine_v45072_Popup_MultiMachine;
                    cboMachine_v45072.Closed += CboMachine_v45072_Closed_MultiMachine;
                    cboMachine_v45072.Properties.View.SelectionChanged += MachineView_v45072_SelectionChanged_MultiMachine;
                    cboMachine_v45072.Properties.View.MouseUp += MachineView_v45072_MouseUp_MultiMachine;

                    // E: nạp danh sách máy theo cấu hình HisMachine_ShowOption
                    LoadMachineByShowOption_v45072();
                }

                InitLookupIcd_v45072();

                WireF1OpenSecondaryIcd_v45072();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void InitLookupIcd_v45072()
        {
            try
            {
                var icdList = BackendDataWorker.Get<HIS_ICD>()
                    .Where(o => o.IS_ACTIVE == IMSys.DbConfig.HIS_RS.COMMON.IS_ACTIVE__TRUE)
                    .OrderBy(o => o.ICD_CODE)
                    .ToList();
                var icdCmList = BackendDataWorker.Get<HIS_ICD_CM>()
                    .Where(o => o.IS_ACTIVE == IMSys.DbConfig.HIS_RS.COMMON.IS_ACTIVE__TRUE)
                    .OrderBy(o => o.ICD_CM_CODE)
                    .ToList();

                SetupLookupIcd_v45072(cboIcdName_v45072, icdList, "ICD_CODE", "ICD_NAME");
                SetupLookupIcd_v45072(cboIcdText_v45072, icdList, "ICD_CODE", "ICD_NAME");

                SetupLookupIcd_v45072(cboIcdCmName_v45072, icdCmList, "ICD_CM_CODE", "ICD_CM_NAME");
                SetupLookupIcd_v45072(cboIcdCmText_v45072, icdCmList, "ICD_CM_CODE", "ICD_CM_NAME");

                if (cboIcdText_v45072 != null)
                    cboIcdText_v45072.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.Standard;
                if (cboIcdCmText_v45072 != null)
                    cboIcdCmText_v45072.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.Standard;

                if (txtIcdCode_v45072 != null)
                    txtIcdCode_v45072.Properties.CharacterCasing = System.Windows.Forms.CharacterCasing.Upper;
                if (txtIcdSubCode_v45072 != null)
                    txtIcdSubCode_v45072.Properties.CharacterCasing = System.Windows.Forms.CharacterCasing.Upper;
                if (txtIcdCmCode_v45072 != null)
                    txtIcdCmCode_v45072.Properties.CharacterCasing = System.Windows.Forms.CharacterCasing.Upper;
                if (txtIcdCmSubCode_v45072 != null)
                    txtIcdCmSubCode_v45072.Properties.CharacterCasing = System.Windows.Forms.CharacterCasing.Upper;

                WireIcdSync_v45072(txtIcdCode_v45072, cboIcdName_v45072, icdList, "ICD_CODE", "ICD_NAME");
                WireIcdSync_v45072(txtIcdSubCode_v45072, cboIcdText_v45072, icdList, "ICD_CODE", "ICD_NAME");
                WireIcdSync_v45072(txtIcdCmCode_v45072, cboIcdCmName_v45072, icdCmList, "ICD_CM_CODE", "ICD_CM_NAME");
                WireIcdSync_v45072(txtIcdCmSubCode_v45072, cboIcdCmText_v45072, icdCmList, "ICD_CM_CODE", "ICD_CM_NAME");

                if (cboIcdName_v45072 != null)
                    cboIcdName_v45072.ButtonClick += CboIcdName_v45072_ButtonClick;
                if (cboIcdCmName_v45072 != null)
                    cboIcdCmName_v45072.ButtonClick += CboIcdCmName_v45072_ButtonClick;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void CboIcdName_v45072_ButtonClick(object sender, DevExpress.XtraEditors.Controls.ButtonPressedEventArgs e)
        {
            try
            {
                if (e.Button.Kind == DevExpress.XtraEditors.Controls.ButtonPredefines.Delete)
                {
                    cboIcdName_v45072.EditValue = null;
                    if (txtIcdCode_v45072 != null) txtIcdCode_v45072.Text = string.Empty;
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void CboIcdCmName_v45072_ButtonClick(object sender, DevExpress.XtraEditors.Controls.ButtonPressedEventArgs e)
        {
            try
            {
                if (e.Button.Kind == DevExpress.XtraEditors.Controls.ButtonPredefines.Delete)
                {
                    cboIcdCmName_v45072.EditValue = null;
                    if (txtIcdCmCode_v45072 != null) txtIcdCmCode_v45072.Text = string.Empty;
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void CboPtttTemp_v45072_ButtonClick(object sender, DevExpress.XtraEditors.Controls.ButtonPressedEventArgs e)
        {
            try
            {
                if (e.Button.Kind == DevExpress.XtraEditors.Controls.ButtonPredefines.Delete)
                    cboPtttTemp_v45072.EditValue = null;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void CboEmotionLess_v45072_ButtonClick(object sender, DevExpress.XtraEditors.Controls.ButtonPressedEventArgs e)
        {
            try
            {
                if (e.Button.Kind == DevExpress.XtraEditors.Controls.ButtonPredefines.Delete)
                {
                    ClearGridLookupDeferred_v45072(cboEmotionLess_v45072, txtEmotionLessCode_v45072);
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        /// <summary>
        /// Xóa giá trị GridLookUpEdit dứt điểm. Phải clear TRỄ (BeginInvoke) vì nếu clear ngay trong ButtonClick
        /// thì editor sẽ resolve lại text -> value khi rời control làm giá trị quay lại. Đồng thời bỏ chọn dòng trên popup.
        /// </summary>
        private void ClearGridLookupDeferred_v45072(DevExpress.XtraEditors.GridLookUpEdit cbo, DevExpress.XtraEditors.TextEdit txtCode)
        {
            if (cbo == null) return;
            MethodInvoker doClear = () =>
            {
                try
                {
                    cbo.EditValue = null;
                    // RefreshEditValue ép editor hiển thị lại theo EditValue (null) -> xóa buffer text,
                    // tránh việc khi rời control editor parse lại text cũ thành value.
                    cbo.RefreshEditValue();
                    if (cbo.Properties != null && cbo.Properties.View != null)
                        cbo.Properties.View.FocusedRowHandle = DevExpress.XtraGrid.GridControl.InvalidRowHandle;
                    if (txtCode != null) txtCode.Text = string.Empty;
                }
                catch (Exception ex) { Inventec.Common.Logging.LogSystem.Warn(ex); }
            };
            try
            {
                if (this.IsHandleCreated) this.BeginInvoke(doClear);
                else doClear();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void CboMachine_v45072_ButtonClick(object sender, DevExpress.XtraEditors.Controls.ButtonPressedEventArgs e)
        {
            try
            {
                if (e.Button.Kind == DevExpress.XtraEditors.Controls.ButtonPredefines.Delete)
                {
                    //xoa CA danh sach may dang chon, khong chi may dau tien
                    this.currentMachineIds_MM = new List<long>();
                    cboMachine_v45072.Properties.NullText = "";
                    ClearGridLookupDeferred_v45072(cboMachine_v45072, null);
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void SetupMultiValueIcdEdit_v45072(DevExpress.XtraEditors.LookUpEdit cbo)
        {
            if (cbo == null) return;
            try
            {
                cbo.Properties.DataSource = null;
                cbo.Properties.Columns.Clear();
                cbo.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.Standard;
                cbo.Properties.ImmediatePopup = false;
                cbo.Properties.ShowDropDown = DevExpress.XtraEditors.Controls.ShowDropDown.Never;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void WireF1OpenSecondaryIcd_v45072()
        {
            try
            {
                if (txtIcdSubCode_v45072 != null)
                    txtIcdSubCode_v45072.KeyUp += CboIcdText_v45072_KeyUp;
                if (cboIcdText_v45072 != null)
                    cboIcdText_v45072.KeyUp += CboIcdText_v45072_KeyUp;
                if (txtIcdCmSubCode_v45072 != null)
                    txtIcdCmSubCode_v45072.KeyUp += CboIcdCmText_v45072_KeyUp;
                if (cboIcdCmText_v45072 != null)
                    cboIcdCmText_v45072.KeyUp += CboIcdCmText_v45072_KeyUp;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void CboIcdText_v45072_KeyUp(object sender, KeyEventArgs e)
        {
            try
            {
                if (e.KeyCode == Keys.F1)
                    OpenSecondaryIcdPopup_v45072(isIcdCm: false);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void CboIcdCmText_v45072_KeyUp(object sender, KeyEventArgs e)
        {
            try
            {
                if (e.KeyCode == Keys.F1)
                    OpenSecondaryIcdPopup_v45072(isIcdCm: true);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void OpenSecondaryIcdPopup_v45072(bool isIcdCm)
        {
            try
            {
                var moduleData = GlobalVariables.currentModuleRaws
                    .FirstOrDefault(o => o.ModuleLink == "HIS.Desktop.Plugins.SecondaryIcd");
                if (moduleData == null || !moduleData.IsPlugin || moduleData.ExtensionInfo == null)
                {
                    XtraMessageBox.Show(
                        MessageUtil.GetMessage(LibraryMessage.Message.Enum.HeThongTBKhongTimThayPluginsCuaChucNangNay),
                        MessageUtil.GetMessage(LibraryMessage.Message.Enum.TieuDeCuaSoThongBaoLaCanhBao),
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string currentCodes, currentNames;
                HIS.Desktop.Common.DelegateRefeshIcdChandoanphu callback;
                if (isIcdCm)
                {
                    currentCodes = txtIcdCmSubCode_v45072 != null ? (txtIcdCmSubCode_v45072.Text ?? string.Empty) : string.Empty;
                    currentNames = cboIcdCmText_v45072 != null ? (cboIcdCmText_v45072.Text ?? string.Empty) : string.Empty;
                    callback = GetStringIcdCms_v45072;
                }
                else
                {
                    currentCodes = txtIcdSubCode_v45072 != null ? (txtIcdSubCode_v45072.Text ?? string.Empty) : string.Empty;
                    currentNames = cboIcdText_v45072 != null ? (cboIcdText_v45072.Text ?? string.Empty) : string.Empty;
                    callback = GetStringIcds_v45072;
                }

                var ado = new HIS.Desktop.ADO.SecondaryIcdADO(callback, currentCodes, currentNames);
                var listArgs = new List<object> { ado };
                if (isIcdCm) listArgs.Add(true);
                var instance = PluginInstance.GetPluginInstance(
                    PluginInstance.GetModuleWithWorkingRoom(moduleData, this.moduleData.RoomId, this.moduleData.RoomTypeId),
                    listArgs);
                if (instance == null) return;
                if (instance is Form) ((Form)instance).Show(this);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void GetStringIcds_v45072(string delegateIcdCodes, string delegateIcdNames)
        {
            try
            {
                if (!string.IsNullOrEmpty(delegateIcdCodes) && txtIcdSubCode_v45072 != null)
                    txtIcdSubCode_v45072.Text = delegateIcdCodes;
                if (!string.IsNullOrEmpty(delegateIcdNames) && cboIcdText_v45072 != null)
                    cboIcdText_v45072.Text = delegateIcdNames;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void GetStringIcdCms_v45072(string delegateIcdCodes, string delegateIcdNames)
        {
            try
            {
                if (!string.IsNullOrEmpty(delegateIcdCodes) && txtIcdCmSubCode_v45072 != null)
                    txtIcdCmSubCode_v45072.Text = delegateIcdCodes;
                if (!string.IsNullOrEmpty(delegateIcdNames) && cboIcdCmText_v45072 != null)
                    cboIcdCmText_v45072.Text = delegateIcdNames;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void SetupLookupIcd_v45072(DevExpress.XtraEditors.LookUpEdit cbo,
            System.Collections.IList dataSource, string codeMember, string nameMember)
        {
            if (cbo == null) return;
            try
            {
                cbo.Properties.DataSource = dataSource;
                cbo.Properties.DisplayMember = nameMember;
                cbo.Properties.ValueMember = codeMember;
                cbo.Properties.Columns.Clear();
                cbo.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo(codeMember, "Mã", 80));
                cbo.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo(nameMember, "Tên", 350));
                cbo.Properties.PopupWidth = 450;
                cbo.Properties.SearchMode = DevExpress.XtraEditors.Controls.SearchMode.AutoFilter;
                cbo.Properties.AutoSearchColumnIndex = 1;
                cbo.Properties.ImmediatePopup = true;
                cbo.Properties.CaseSensitiveSearch = false;
            }
            catch (Exception ex) { Inventec.Common.Logging.LogSystem.Warn(ex); }
        }

        private bool isSyncingIcd_v45072 = false;

        private void WireIcdSync_v45072(DevExpress.XtraEditors.TextEdit txtCode,
            DevExpress.XtraEditors.LookUpEdit cbo,
            System.Collections.IList dataSource, string codeMember, string nameMember)
        {
            if (txtCode == null || cbo == null) return;
            try
            {
                cbo.EditValueChanged += (s, e) =>
                {
                    if (isSyncingIcd_v45072) return;
                    try
                    {
                        isSyncingIcd_v45072 = true;
                        var val = cbo.EditValue as string;
                        txtCode.Text = string.IsNullOrEmpty(val) ? string.Empty : val;
                    }
                    catch (Exception ex) { Inventec.Common.Logging.LogSystem.Warn(ex); }
                    finally { isSyncingIcd_v45072 = false; }
                };
                EventHandler doSyncTextToCombo = (s2, e2) =>
                {
                    if (isSyncingIcd_v45072) return;
                    try
                    {
                        isSyncingIcd_v45072 = true;
                        var code = (txtCode.Text ?? string.Empty).Trim();
                        if (string.IsNullOrEmpty(code))
                        {
                            cbo.EditValue = null;
                            cbo.Text = string.Empty;
                            return;
                        }
                        if (code.Contains(";") || code.Contains(","))
                        {
                            char sep = code.Contains(";") ? ';' : ',';
                            var codes = code.Split(sep);
                            var names = new List<string>();
                            foreach (var c in codes)
                            {
                                var t = (c ?? string.Empty).Trim();
                                if (string.IsNullOrEmpty(t)) { names.Add(string.Empty); continue; }
                                string foundName = string.Empty;
                                foreach (var item in dataSource)
                                {
                                    if (item == null) continue;
                                    var pCode = item.GetType().GetProperty(codeMember);
                                    var pName = item.GetType().GetProperty(nameMember);
                                    if (pCode == null || pName == null) continue;
                                    var ic = pCode.GetValue(item, null) as string;
                                    if (ic != null && ic.Equals(t, StringComparison.OrdinalIgnoreCase))
                                    {
                                        foundName = pName.GetValue(item, null) as string ?? string.Empty;
                                        break;
                                    }
                                }
                                names.Add(foundName);
                            }
                            cbo.EditValue = null;
                            cbo.Text = string.Join(sep.ToString(), names);
                            return;
                        }
                        string matchedCode = null;
                        foreach (var item in dataSource)
                        {
                            if (item == null) continue;
                            var propInfo = item.GetType().GetProperty(codeMember);
                            if (propInfo == null) continue;
                            var itemCode = propInfo.GetValue(item, null) as string;
                            if (itemCode != null && itemCode.Equals(code, StringComparison.OrdinalIgnoreCase))
                            {
                                matchedCode = itemCode;
                                break;
                            }
                        }
                        cbo.EditValue = matchedCode != null ? (object)matchedCode : (object)code;
                    }
                    catch (Exception ex) { Inventec.Common.Logging.LogSystem.Warn(ex); }
                    finally { isSyncingIcd_v45072 = false; }
                };

                txtCode.KeyDown += (s, e) =>
                {
                    if (e.KeyCode == Keys.Enter)
                    {
                        doSyncTextToCombo(s, e);
                        e.Handled = true;
                    }
                };
                txtCode.Leave += (s, e) => doSyncTextToCombo(s, e);
            }
            catch (Exception ex) { Inventec.Common.Logging.LogSystem.Warn(ex); }
        }

        private void FillExtendedDataWhenClickRow(SereServView1ADO row)
        {
            try
            {
                if (row == null) return;

                EnsureExtendedCombosInited_v45072();

                // E: nạp lại danh sách máy theo dịch vụ/phòng của dòng đang chọn (option 1 phụ thuộc dịch vụ)
                LoadMachineByShowOption_v45072();

                // C: bôi màu nhãn Vô cảm NGAY khi load dòng (nếu là dịch vụ bắt buộc nhập vô cảm)
                ApplyEmotionLessRequiredColor_v45072();

                HIS_SERE_SERV_EXT extData = LoadSereServExt_v45072(row.ID);
                currentSereServExt_v45072 = extData;
                currentSereServPttt_v45072 = this.sp;

                if (this.sp != null)
                {
                    FillIcd_v45072(txtIcdCode_v45072, cboIcdName_v45072, this.sp.ICD_CODE, isIcdCm: false);
                    if (txtIcdSubCode_v45072 != null) txtIcdSubCode_v45072.Text = this.sp.ICD_SUB_CODE ?? "";
                    if (cboIcdText_v45072 != null) cboIcdText_v45072.Text = this.sp.ICD_TEXT ?? string.Empty;

                    FillIcd_v45072(txtIcdCmCode_v45072, cboIcdCmName_v45072, this.sp.ICD_CM_CODE, isIcdCm: true);
                    if (txtIcdCmSubCode_v45072 != null) txtIcdCmSubCode_v45072.Text = this.sp.ICD_CM_SUB_CODE ?? "";
                    if (cboIcdCmText_v45072 != null) cboIcdCmText_v45072.Text = this.sp.ICD_CM_TEXT ?? string.Empty;

                    if (cboEmotionLess_v45072 != null) cboEmotionLess_v45072.EditValue = this.sp.EMOTIONLESS_METHOD_ID;
                    if (txtManner_v45072 != null)
                        txtManner_v45072.Text = !string.IsNullOrWhiteSpace(this.sp.MANNER)
                            ? this.sp.MANNER
                            : (row.TDL_SERVICE_NAME ?? "");
                }
                else
                {
                    ClearExtendedControls_v45072();
                    DefaultIcdFromServiceReq_v45072();
                    if (txtManner_v45072 != null)
                        txtManner_v45072.Text = row.TDL_SERVICE_NAME ?? "";
                }

                if (extData != null)
                {
                    //tich lai CA danh sach may da luu (MACHINE_IDS), du lieu cu chi co 1 may van doc duoc
                    RestoreSavedMachines_MM(extData);
                    if (txtConclude_v45072 != null) txtConclude_v45072.Text = extData.CONCLUDE ?? "";
                    if (txtInstructionNote_v45072 != null) txtInstructionNote_v45072.Text = extData.INSTRUCTION_NOTE ?? "";
                    if (txtDescription_v45072 != null) txtDescription_v45072.Text = extData.DESCRIPTION ?? "";
                    if (txtNote_v45072 != null) txtNote_v45072.Text = extData.NOTE ?? "";

                    row.BEGIN_TIME_STR = extData.BEGIN_TIME.HasValue
                        ? Inventec.Common.DateTime.Convert.TimeNumberToTimeString(extData.BEGIN_TIME.Value)
                        : "";
                    row.END_TIME_STR = extData.END_TIME.HasValue
                        ? Inventec.Common.DateTime.Convert.TimeNumberToTimeString(extData.END_TIME.Value)
                        : "";
                    if (gridControl1 != null) gridControl1.RefreshDataSource();
                }

                ApplyBeginEndTime_v45072(row, extData);

                LoadExcuteTime_v45072(row, extData);

                // Mô tả tự lấy từ Ghi chú BSCĐ (INSTRUCTION_NOTE) khi chưa có mô tả
                if (txtDescription_v45072 != null
                    && string.IsNullOrWhiteSpace(txtDescription_v45072.Text)
                    && txtInstructionNote_v45072 != null
                    && !string.IsNullOrWhiteSpace(txtInstructionNote_v45072.Text))
                {
                    txtDescription_v45072.Text = txtInstructionNote_v45072.Text;
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void LoadExcuteTime_v45072(SereServView1ADO row, HIS_SERE_SERV_EXT extData)
        {
            try
            {
                if (spnTimeProcess_v45072 == null) return;

                if (extData != null && extData.BEGIN_TIME.HasValue && extData.END_TIME.HasValue)
                {
                    var dtBegin = Inventec.Common.DateTime.Convert.TimeNumberToSystemDateTime(extData.BEGIN_TIME.Value);
                    var dtEnd = Inventec.Common.DateTime.Convert.TimeNumberToSystemDateTime(extData.END_TIME.Value);
                    if (dtBegin.HasValue && dtEnd.HasValue && dtEnd.Value > dtBegin.Value)
                    {
                        double totalMinutes = (dtEnd.Value - dtBegin.Value).TotalMinutes;
                        spnTimeProcess_v45072.EditValue = (decimal)totalMinutes;
                        return;
                    }
                }

                if (row != null && row.SERVICE_ID > 0)
                {
                    var service = BackendDataWorker.Get<HIS_SERVICE>()
                        .FirstOrDefault(o => o.ID == row.SERVICE_ID);
                    if (service != null && service.ESTIMATE_DURATION.HasValue && service.ESTIMATE_DURATION.Value > 0)
                    {
                        spnTimeProcess_v45072.EditValue = service.ESTIMATE_DURATION.Value;
                        return;
                    }
                }

                spnTimeProcess_v45072.EditValue = (decimal)0;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private HIS_SERE_SERV_EXT LoadSereServExt_v45072(long sereServId)
        {
            try
            {
                if (sereServId <= 0) return null;
                CommonParam param = new CommonParam();
                var filter = new HisSereServExtFilter();
                filter.SERE_SERV_ID = sereServId;
                var lst = new BackendAdapter(param).Get<List<HIS_SERE_SERV_EXT>>(
                    HisRequestUriStore.MOSHIS_HIS_SERE_SERV_EXT_GET, ApiConsumers.MosConsumer, filter, param);
                if (lst != null && lst.Count > 0) return lst.First();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
            return null;
        }

        private void FillIcd_v45072(DevExpress.XtraEditors.TextEdit txtCode,
            DevExpress.XtraEditors.LookUpEdit cbo, string code, bool isIcdCm)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(code))
                {
                    if (txtCode != null) txtCode.Text = "";
                    if (cbo != null) cbo.EditValue = null;
                    return;
                }
                code = code.Trim();
                if (isIcdCm)
                {
                    var icd = BackendDataWorker.Get<HIS_ICD_CM>()
                        .FirstOrDefault(o => o.ICD_CM_CODE == code);
                    if (icd != null)
                    {
                        if (txtCode != null) txtCode.Text = icd.ICD_CM_CODE;
                        if (cbo != null) cbo.EditValue = icd.ICD_CM_CODE;
                    }
                    else
                    {
                        if (txtCode != null) txtCode.Text = code;
                        if (cbo != null) cbo.EditValue = null;
                    }
                }
                else
                {
                    var icd = BackendDataWorker.Get<HIS_ICD>()
                        .FirstOrDefault(o => o.ICD_CODE == code);
                    if (icd != null)
                    {
                        if (txtCode != null) txtCode.Text = icd.ICD_CODE;
                        if (cbo != null) cbo.EditValue = icd.ICD_CODE;
                    }
                    else
                    {
                        if (txtCode != null) txtCode.Text = code;
                        if (cbo != null) cbo.EditValue = null;
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void DefaultIcdFromServiceReq_v45072()
        {
            try
            {
                var sr = this.currentServiceReq_v45072;
                if (sr != null)
                {
                    FillIcd_v45072(txtIcdCode_v45072, cboIcdName_v45072, sr.ICD_CODE, isIcdCm: false);

                    if (txtIcdSubCode_v45072 != null) txtIcdSubCode_v45072.Text = sr.ICD_SUB_CODE ?? "";
                    if (cboIcdText_v45072 != null) cboIcdText_v45072.Text = sr.ICD_TEXT ?? string.Empty;
                }

                if (this.currentRow != null && this.currentRow.SERVICE_ID > 0)
                {
                    var service = BackendDataWorker.Get<HIS_SERVICE>()
                        .FirstOrDefault(o => o.ID == this.currentRow.SERVICE_ID);
                    if (service != null && service.ICD_CM_ID.HasValue)
                    {
                        var icdCm = BackendDataWorker.Get<HIS_ICD_CM>()
                            .FirstOrDefault(o => o.ID == service.ICD_CM_ID.Value);
                        if (icdCm != null)
                        {
                            if (txtIcdCmCode_v45072 != null) txtIcdCmCode_v45072.Text = icdCm.ICD_CM_CODE;
                            if (cboIcdCmName_v45072 != null) cboIcdCmName_v45072.EditValue = icdCm.ICD_CM_CODE;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void ClearExtendedControls_v45072()
        {
            try
            {
                if (txtIcdCode_v45072 != null) txtIcdCode_v45072.Text = "";
                if (cboIcdName_v45072 != null) cboIcdName_v45072.EditValue = null;
                if (txtIcdSubCode_v45072 != null) txtIcdSubCode_v45072.Text = "";
                if (cboIcdText_v45072 != null) cboIcdText_v45072.Text = string.Empty;
                if (txtIcdCmCode_v45072 != null) txtIcdCmCode_v45072.Text = "";
                if (cboIcdCmName_v45072 != null) cboIcdCmName_v45072.EditValue = null;
                if (txtIcdCmSubCode_v45072 != null) txtIcdCmSubCode_v45072.Text = "";
                if (cboIcdCmText_v45072 != null) cboIcdCmText_v45072.Text = string.Empty;
                if (cboEmotionLess_v45072 != null) cboEmotionLess_v45072.EditValue = null;
                if (txtManner_v45072 != null) txtManner_v45072.Text = "";
                ClearMachines_MM();
                if (txtConclude_v45072 != null) txtConclude_v45072.Text = "";
                if (txtInstructionNote_v45072 != null) txtInstructionNote_v45072.Text = "";
                if (txtDescription_v45072 != null) txtDescription_v45072.Text = "";
                if (txtNote_v45072 != null) txtNote_v45072.Text = "";
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void ApplyBeginEndTime_v45072(SereServView1ADO row, HIS_SERE_SERV_EXT extData)
        {
            try
            {
                if (extData != null && extData.BEGIN_TIME.HasValue)
                {
                    var dt = Inventec.Common.DateTime.Convert.TimeNumberToSystemDateTime(extData.BEGIN_TIME.Value);
                    if (dt.HasValue) dteStart.DateTime = dt.Value;
                }
                else
                {
                    string cfg = Config.HisConfigCFG.TakeIntrucionTimeByServiceReq;
                    bool isProc = false, isSurg = false;
                    if (row != null && row.SERVICE_ID > 0)
                    {
                        var svc = BackendDataWorker.Get<V_HIS_SERVICE>().FirstOrDefault(o => o.ID == row.SERVICE_ID);
                        if (svc != null)
                        {
                            isProc = svc.SERVICE_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__TT;
                            isSurg = svc.SERVICE_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__PT;
                        }
                    }
                    if (cfg == "1" && isProc && row != null)
                    {
                        var dt = Inventec.Common.DateTime.Convert.TimeNumberToSystemDateTime(row.INTRUCTION_TIME);
                        if (dt.HasValue) dteStart.DateTime = dt.Value;
                    }
                    else if (cfg == "2" && (isProc || isSurg) && row != null)
                    {
                        var dt = Inventec.Common.DateTime.Convert.TimeNumberToSystemDateTime(row.INTRUCTION_TIME);
                        if (dt.HasValue) dteStart.DateTime = dt.Value;
                    }
                    else if (cfg == "3" && (isProc || isSurg))
                    {
                        dteStart.DateTime = DateTime.Now;
                    }
                }

                if (extData != null && extData.END_TIME.HasValue)
                {
                    var dt = Inventec.Common.DateTime.Convert.TimeNumberToSystemDateTime(extData.END_TIME.Value);
                    if (dt.HasValue) dteFinish.DateTime = dt.Value;
                }
                else
                {
                    RecomputeDteFinish_v45072();
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void RecomputeDteFinish_v45072()
        {
            try
            {
                if (dteStart == null || dteStart.EditValue == null || dteStart.DateTime == DateTime.MinValue) return;
                if (spnTimeProcess_v45072 == null || spnTimeProcess_v45072.EditValue == null) return;
                decimal mins = 0;
                decimal.TryParse(spnTimeProcess_v45072.EditValue.ToString(), out mins);
                if (mins <= 0) return;
                dteFinish.DateTime = dteStart.DateTime.AddMinutes((double)mins);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void SpnTimeProcess_v45072_EditValueChanged(object sender, EventArgs e)
        {
            try { RecomputeDteFinish_v45072(); }
            catch (Exception ex) { Inventec.Common.Logging.LogSystem.Warn(ex); }
        }

        private void DteStart_v45072_EditValueChanged(object sender, EventArgs e)
        {
            try { RecomputeDteFinish_v45072(); }
            catch (Exception ex) { Inventec.Common.Logging.LogSystem.Warn(ex); }
        }

        #region Danh sách y lệnh (button btnDanhSachYLenh)
        private void BtnDanhSachYLenh_v45072_Click(object sender, EventArgs e)
        {
            try
            {
                if (currentRow == null || !currentRow.TDL_TREATMENT_ID.HasValue || currentRow.TDL_TREATMENT_ID <= 0)
                {
                    XtraMessageBox.Show(
                        Resources.ResourceMessage.ChuaChonYLenh,
                        MessageUtil.GetMessage(LibraryMessage.Message.Enum.TieuDeCuaSoThongBaoLaThongBao),
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var targetModule = GlobalVariables.currentModuleRaws
                    .FirstOrDefault(o => o.ModuleLink == ModuleLinkString.ServiceReqList);
                if (targetModule == null || !targetModule.IsPlugin || targetModule.ExtensionInfo == null)
                {
                    XtraMessageBox.Show(
                        MessageUtil.GetMessage(LibraryMessage.Message.Enum.HeThongTBKhongTimThayPluginsCuaChucNangNay),
                        MessageUtil.GetMessage(LibraryMessage.Message.Enum.TieuDeCuaSoThongBaoLaCanhBao),
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var treatment = new HIS_TREATMENT { ID = currentRow.TDL_TREATMENT_ID ?? 0 };

                var listArgs = new List<object>();
                listArgs.Add(treatment);

                var instance = PluginInstance.GetPluginInstance(
                    PluginInstance.GetModuleWithWorkingRoom(targetModule, this.moduleData.RoomId, this.moduleData.RoomTypeId),
                    listArgs);

                if (instance is Form)
                    ((Form)instance).ShowDialog();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }
        #endregion

        #region E: Load Máy thực hiện theo HisMachine_ShowOption

        /// <summary>
        /// Nạp danh sách Máy cho cboMachine_v45072 theo cấu hình HisMachine_ShowOption:
        /// 1 = HIS_SERVICE_MACHINE (IS_ACTIVE=1, SERVICE_ID = dịch vụ đang xử lý);
        /// 2/khác = HIS_MACHINE có phòng đang mở nằm trong ROOM_IDS.
        /// </summary>
        private void LoadMachineByShowOption_v45072()
        {
            try
            {
                if (cboMachine_v45072 == null) return;

                string opt = Config.HisConfigCFG.HisMachineShowOption;
                long roomId = this.moduleData != null ? this.moduleData.RoomId : 0;

                List<HIS_MACHINE> datas = BackendDataWorker.Get<HIS_MACHINE>()
                    .Where(o => o.IS_ACTIVE == IMSys.DbConfig.HIS_RS.COMMON.IS_ACTIVE__TRUE)
                    .ToList();

                if (opt == "1")
                {
                    long serviceId = currentRow != null ? currentRow.SERVICE_ID : 0;
                    if (serviceId > 0)
                    {
                        var serviceMachines = BackendDataWorker.Get<HIS_SERVICE_MACHINE>();
                        var allowIds = serviceMachines != null
                            ? serviceMachines.Where(sm => sm.IS_ACTIVE == IMSys.DbConfig.HIS_RS.COMMON.IS_ACTIVE__TRUE
                                                       && sm.SERVICE_ID == serviceId)
                                             .Select(sm => sm.MACHINE_ID).Distinct().ToList()
                            : new List<long>();
                        datas = allowIds.Count > 0 ? datas.Where(m => allowIds.Contains(m.ID)).ToList() : new List<HIS_MACHINE>();
                    }
                    else
                    {
                        datas = new List<HIS_MACHINE>();
                    }
                }
                else
                {
                    // opt == "2" hoặc khác: theo HIS_MACHINE.ROOM_IDS chứa phòng đang mở
                    datas = datas.Where(m => ("," + m.ROOM_IDS + ",").Contains("," + roomId + ",")).ToList();
                }

                datas = datas.OrderBy(o => o.MACHINE_CODE).ToList();
                cboMachine_v45072.Properties.DataSource = datas;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        #endregion

        #region C + D: Validate Vô cảm + bắt buộc Mô tả

        /// <summary>
        /// Bôi màu nhãn "Vô cảm" theo trạng thái bắt buộc — gọi NGAY khi load/chọn dòng.
        /// Bắt buộc (Maroon) khi config RequiredEmotionlessMethodOption = 1/2 và dịch vụ là Phẫu thuật (PT).
        /// Ngược lại trả về màu mặc định.
        /// </summary>
        private void ApplyEmotionLessRequiredColor_v45072()
        {
            try
            {
                if (lciEmotionLess_v45072 == null) return;

                bool required = false;
                string opt = Config.HisConfigCFG.RequiredEmotionlessMethodOption;
                if ((opt == "1" || opt == "2") && currentRow != null && currentRow.SERVICE_ID > 0)
                {
                    var svc = BackendDataWorker.Get<V_HIS_SERVICE>().FirstOrDefault(o => o.ID == currentRow.SERVICE_ID);
                    if (svc != null && svc.SERVICE_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__PT)
                        required = true;
                }

                lciEmotionLess_v45072.AppearanceItemCaption.ForeColor =
                    required ? System.Drawing.Color.Maroon : System.Drawing.Color.Empty;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }


        /// <summary>
        /// Kiểm tra phương pháp Vô cảm (theo config RequiredEmotionlessMethodOption + loại PT/TT)
        /// và bắt buộc nhập Mô tả. Trả về true nếu được phép lưu tiếp.
        /// </summary>
        private bool ValidateRequiredVoCamMoTa_v45072()
        {
            try
            {
                // Đồng bộ lại màu nhãn Vô cảm theo trạng thái hiện tại (đã bôi từ lúc load)
                ApplyEmotionLessRequiredColor_v45072();

                // C: Vô cảm
                bool emoEmpty = cboEmotionLess_v45072 == null || cboEmotionLess_v45072.EditValue == null
                    || string.IsNullOrEmpty(cboEmotionLess_v45072.EditValue.ToString());
                if (emoEmpty)
                {
                    bool isPT = false, isTT = false;
                    if (currentRow != null && currentRow.SERVICE_ID > 0)
                    {
                        var svc = BackendDataWorker.Get<V_HIS_SERVICE>().FirstOrDefault(o => o.ID == currentRow.SERVICE_ID);
                        if (svc != null)
                        {
                            isPT = svc.SERVICE_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__PT;
                            isTT = svc.SERVICE_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__TT;
                        }
                    }
                    string opt = Config.HisConfigCFG.RequiredEmotionlessMethodOption;

                    if ((opt == "1" || opt == "2") && isPT)
                    {
                        // Nhãn Vô cảm đã được bôi Maroon từ lúc load (ApplyEmotionLessRequiredColor_v45072) — chỉ chặn lưu
                        XtraMessageBox.Show(
                            Resources.ResourceMessage.ChuaNhapPhuongPhapVoCam,
                            MessageUtil.GetMessage(LibraryMessage.Message.Enum.TieuDeCuaSoThongBaoLaCanhBao),
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        if (cboEmotionLess_v45072 != null) { cboEmotionLess_v45072.Focus(); cboEmotionLess_v45072.ShowPopup(); }
                        return false;
                    }
                    else if (opt == "2" && isTT)
                    {
                        // Cảnh báo Có/Không
                        if (XtraMessageBox.Show(
                                Resources.ResourceMessage.ChuaNhapVoCamCoMuonTiepTuc,
                                MessageUtil.GetMessage(LibraryMessage.Message.Enum.TieuDeCuaSoThongBaoLaThongBao),
                                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                        {
                            return false;
                        }
                    }
                }

                // D: Mô tả bắt buộc nhập
                if (txtDescription_v45072 != null && string.IsNullOrWhiteSpace(txtDescription_v45072.Text))
                {
                    XtraMessageBox.Show(
                        Resources.ResourceMessage.ChuaNhapMoTa,
                        MessageUtil.GetMessage(LibraryMessage.Message.Enum.TieuDeCuaSoThongBaoLaCanhBao),
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    if (tabDescription_v45072 != null && tabPageMoTa_v45072 != null)
                        tabDescription_v45072.SelectedTabPage = tabPageMoTa_v45072;
                    if (txtDescription_v45072 != null) txtDescription_v45072.Focus();
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
                return true; // Lỗi nghiệp vụ kiểm tra -> không chặn lưu (fail-safe)
            }
        }

        #endregion

        #region Helper Build SDO (gọi từ btnSave_Click trong _Right.cs)

        internal void FillPtttFields_v45072(HIS_SERE_SERV_PTTT pttt)
        {
            try
            {
                if (pttt == null || currentRow == null) return;
                if (this.sp != null)
                {
                    try { Inventec.Common.Mapper.DataObjectMapper.Map<HIS_SERE_SERV_PTTT>(pttt, this.sp); }
                    catch (Exception exMap) { Inventec.Common.Logging.LogSystem.Warn(exMap); }
                }
                pttt.SERE_SERV_ID = currentRow.ID;
                pttt.TDL_TREATMENT_ID = currentRow.TDL_TREATMENT_ID;

                if (txtIcdCode_v45072 != null && !string.IsNullOrWhiteSpace(txtIcdCode_v45072.Text))
                {
                    string code = txtIcdCode_v45072.Text.Trim().ToUpper();
                    var icd = BackendDataWorker.Get<HIS_ICD>().FirstOrDefault(o => o.ICD_CODE == code);
                    if (icd != null)
                    {
                        pttt.ICD_CODE = icd.ICD_CODE;
                        pttt.ICD_NAME = icd.ICD_NAME;
                    }
                    else
                    {
                        pttt.ICD_CODE = code;
                        pttt.ICD_NAME = null;   // Clear NAME nếu code không tìm thấy
                    }
                }
                else
                {
                    pttt.ICD_CODE = null;       // Explicit clear khi user xóa text
                    pttt.ICD_NAME = null;
                }
                if (txtIcdSubCode_v45072 != null) pttt.ICD_SUB_CODE = (txtIcdSubCode_v45072.Text ?? "").Trim();
                if (cboIcdText_v45072 != null) pttt.ICD_TEXT = (cboIcdText_v45072.Text ?? string.Empty).Trim();

                if (txtIcdCmCode_v45072 != null && !string.IsNullOrWhiteSpace(txtIcdCmCode_v45072.Text))
                {
                    string codeCm = txtIcdCmCode_v45072.Text.Trim().ToUpper();
                    var icdCm = BackendDataWorker.Get<HIS_ICD_CM>().FirstOrDefault(o => o.ICD_CM_CODE == codeCm);
                    if (icdCm != null)
                    {
                        pttt.ICD_CM_CODE = icdCm.ICD_CM_CODE;
                        pttt.ICD_CM_NAME = icdCm.ICD_CM_NAME;
                    }
                    else
                    {
                        pttt.ICD_CM_CODE = codeCm;
                        pttt.ICD_CM_NAME = null;
                    }
                }
                else
                {
                    pttt.ICD_CM_CODE = null;
                    pttt.ICD_CM_NAME = null;
                }
                if (txtIcdCmSubCode_v45072 != null) pttt.ICD_CM_SUB_CODE = (txtIcdCmSubCode_v45072.Text ?? "").Trim();
                if (cboIcdCmText_v45072 != null) pttt.ICD_CM_TEXT = (cboIcdCmText_v45072.Text ?? string.Empty).Trim();

                if (cboEmotionLess_v45072 != null && cboEmotionLess_v45072.EditValue != null)
                {
                    long emoId;
                    if (long.TryParse(cboEmotionLess_v45072.EditValue.ToString(), out emoId))
                        pttt.EMOTIONLESS_METHOD_ID = emoId;
                    else
                        pttt.EMOTIONLESS_METHOD_ID = null;
                }
                else
                {
                    pttt.EMOTIONLESS_METHOD_ID = null;
                }
                if (txtManner_v45072 != null) pttt.MANNER = (txtManner_v45072.Text ?? "").Trim();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        internal void FillExtFields_v45072(HIS_SERE_SERV_EXT ext)
        {
            try
            {
                if (ext == null || currentRow == null) return;
                ext.SERE_SERV_ID = currentRow.ID;

                //dat NHIEU may: ghi ca 4 truong MACHINE_ID/CODE (may dau tien) va MACHINE_IDS/CODES (ca danh sach)
                ApplyMachinesToExt_MM(ext);
                if (txtInstructionNote_v45072 != null) ext.INSTRUCTION_NOTE = (txtInstructionNote_v45072.Text ?? "").Trim();
                if (txtConclude_v45072 != null) ext.CONCLUDE = (txtConclude_v45072.Text ?? "").Trim();
                if (txtDescription_v45072 != null) ext.DESCRIPTION = (txtDescription_v45072.Text ?? "").Trim();
                if (txtNote_v45072 != null) ext.NOTE = (txtNote_v45072.Text ?? "").Trim();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        /// <summary>
        /// Viec 3353 (PT-56272): kiem tra thuoc/vat tu di kem truoc khi gui IsFinished = true.
        /// Ket thuc qua SurgUpdate la ket thuc CA y lenh nen kiem tra moi dich vu cua y lenh (thu vien tu lay qua SERVICE_REQ_ID).
        /// true = duoc ket thuc; false = da hien hop chan. Loi ky thuat -> cho qua (fail-open nhu thu vien).
        /// </summary>
        internal bool IsMediMateFinishAllowed_3353(MOS.EFMODEL.DataModels.HIS_SERE_SERV_EXT savingExt)
        {
            try
            {
                if (currentRow == null)
                    return true;
                // Y lenh da hoan thanh (sua lai sau ket thuc): khong con gi de chan, giu dong bo FINISH_TIME nhu cu
                if (currentRow.SERVICE_REQ_STT_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_STT.ID__HT)
                    return true;
                return CallCheckRequireMediMate_3353(savingExt);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
                return true;
            }
        }

        /// <summary>
        /// Goi thu vien o ham rieng khong inline: thieu/lech DLL thu vien thi loi nap assembly nem ra khi JIT ham NAY,
        /// nen van bi catch cua IsMediMateFinishAllowed_3353 bat duoc (fail-open), khong lam hong nut Luu.
        /// </summary>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private bool CallCheckRequireMediMate_3353(MOS.EFMODEL.DataModels.HIS_SERE_SERV_EXT savingExt)
        {
            HIS.Desktop.Plugins.Library.CheckRequireMediMate.ADO.SereServCheckADO row = new HIS.Desktop.Plugins.Library.CheckRequireMediMate.ADO.SereServCheckADO();
            // TN-101 (tai lieu 3688): may tren ext dang luu cung lenh SurgUpdate + IsFinished nay (chua co tren server)
            row.HAS_MACHINE = savingExt != null && (savingExt.MACHINE_ID > 0 || !String.IsNullOrWhiteSpace(savingExt.MACHINE_IDS));
            row.ID = currentRow.ID;
            row.SERVICE_ID = currentRow.SERVICE_ID;
            row.SERVICE_REQ_ID = currentRow.SERVICE_REQ_ID;
            row.TDL_SERVICE_CODE = currentRow.TDL_SERVICE_CODE;
            row.TDL_SERVICE_NAME = currentRow.TDL_SERVICE_NAME;
            row.IS_NO_EXECUTE = currentRow.IS_NO_EXECUTE;
            row.IS_DELETE = currentRow.IS_DELETE;

            // SurgUpdate + IsFinished ket thuc CA y lenh -> kiem tra moi dich vu cua y lenh (thu vien tu lay theo SERVICE_REQ_ID)
            if (currentRow.SERVICE_REQ_ID.HasValue && currentRow.SERVICE_REQ_ID.Value > 0)
                return HIS.Desktop.Plugins.Library.CheckRequireMediMate.CheckRequireMediMateManager.CheckBeforeFinishByServiceReqIds(new List<long>() { currentRow.SERVICE_REQ_ID.Value },
                    new List<HIS.Desktop.Plugins.Library.CheckRequireMediMate.ADO.SereServCheckADO>() { row });

            return HIS.Desktop.Plugins.Library.CheckRequireMediMate.CheckRequireMediMateManager.CheckBeforeFinish(new List<HIS.Desktop.Plugins.Library.CheckRequireMediMate.ADO.SereServCheckADO>() { row });
        }

        internal bool ComputeIsFinished_v45072()
        {
            try
            {
                bool chkOk = chkKT_v45072 != null && chkKT_v45072.Checked;
                bool dtOk = dteFinish != null && dteFinish.EditValue != null && dteFinish.DateTime != DateTime.MinValue;
                if (!chkOk || !dtOk) return false;

                string allow = Config.HisConfigCFG.AllowFinishWhenAccountIsDoctor;
                if (allow == "1" && !IsCurrentUserDoctor_v45072())
                {
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
                return false;
            }
        }

        internal bool IsCurrentUserDoctor_v45072()
        {
            try
            {
                string loginName = Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginName();
                var emp = BackendDataWorker.Get<V_HIS_EMPLOYEE>().FirstOrDefault(o => o.LOGINNAME == loginName);
                return (emp != null && emp.IS_DOCTOR.HasValue && emp.IS_DOCTOR.Value == 1);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
                return false;
            }
        }

        internal bool CheckCanFinishByDoctorRole_v45072()
        {
            try
            {
                if (chkKT_v45072 == null || !chkKT_v45072.Checked) return true; // Không check KT → không cần check role
                string allow = Config.HisConfigCFG.AllowFinishWhenAccountIsDoctor;
                if (allow != "1") return true;
                if (IsCurrentUserDoctor_v45072()) return true;

                XtraMessageBox.Show(
                    Resources.ResourceMessage.TaiKhoanKhongPhaiBacSi,
                    MessageUtil.GetMessage(LibraryMessage.Message.Enum.TieuDeCuaSoThongBaoLaCanhBao),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
                return true; // Lỗi check → cho phép save (fail-safe)
            }
        }

        #endregion

        #region ControlState cho chkKT_v45072

        private void InitControlState_v45072()
        {
            try
            {
                isNotLoadWhileChangeControlStateInFirst = true;
                controlStateWorker = new HIS.Desktop.Library.CacheClient.ControlStateWorker();
                currentControlStateRDO = controlStateWorker.GetData(moduleLink_v45072);
                if (currentControlStateRDO != null && currentControlStateRDO.Count > 0)
                {
                    foreach (var item in currentControlStateRDO)
                    {
                        if (chkKT_v45072 != null && item.KEY == chkKT_v45072.Name)
                            chkKT_v45072.Checked = item.VALUE == "1";
                    }
                }
                isNotLoadWhileChangeControlStateInFirst = false;
            }
            catch (Exception ex)
            {
                isNotLoadWhileChangeControlStateInFirst = false;
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void ChkKT_v45072_CheckedChanged(object sender, EventArgs e)
        {
            if (isNotLoadWhileChangeControlStateInFirst) return;
            try
            {
                if (chkKT_v45072 == null) return;
                var item = currentControlStateRDO != null
                    ? currentControlStateRDO.FirstOrDefault(o => o.KEY == chkKT_v45072.Name && o.MODULE_LINK == moduleLink_v45072)
                    : null;
                if (item != null)
                {
                    item.VALUE = chkKT_v45072.Checked ? "1" : "";
                }
                else
                {
                    if (currentControlStateRDO == null)
                        currentControlStateRDO = new List<HIS.Desktop.Library.CacheClient.ControlStateRDO>();
                    currentControlStateRDO.Add(new HIS.Desktop.Library.CacheClient.ControlStateRDO
                    {
                        KEY = chkKT_v45072.Name,
                        MODULE_LINK = moduleLink_v45072,
                        VALUE = chkKT_v45072.Checked ? "1" : ""
                    });
                }
                if (controlStateWorker != null)
                    controlStateWorker.SetData(currentControlStateRDO);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }
        #endregion
    }
}
