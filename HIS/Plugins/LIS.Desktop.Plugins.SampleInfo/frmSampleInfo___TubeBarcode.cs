/* IVT
 * @Project : hisnguonmo
 * Copyright (C) 2017 INVENTEC
 *
 * This program is free software: you can redistribute it and/or modify
 * it under the terms of the GNU General Public License as published by
 * the Free Software Foundation, either version 3 of the License, or
 * (at your option) any later version.
 *
 * This program is distributed in the hope that it will be useful,
 * but WITHOUT ANY WARRANTY; without even the implied warranty of
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
 * GNU General Public License for more details.
 *
 * You should have received a copy of the GNU General Public License
 * along with this program. If not, see <http://www.gnu.org/licenses/>.
 */
using Bartender.PrintClient;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraLayout;
using DevExpress.XtraLayout.Utils;
using HIS.Desktop.ApiConsumer;
using HIS.Desktop.LocalStorage.BackendData;
using HIS.Desktop.LocalStorage.LocalData;
using HIS.Desktop.Utility;
using Inventec.Common.Adapter;
using Inventec.Common.Logging;
using Inventec.Core;
using Inventec.Desktop.Common.Message;
using LIS.Desktop.Plugins.SampleInfo.ADO;
using LIS.Desktop.Plugins.SampleInfo.Config;
using LIS.EFMODEL.DataModels;
using LIS.Filter;
using MOS.EFMODEL.DataModels;
using MOS.Filter;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace LIS.Desktop.Plugins.SampleInfo
{
    /// <summary>
    /// Lấy mẫu và in barcode theo từng loại mẫu (mã ống). PTTK BV ĐK Điện Biên, Phần B mục 4.1.1.
    /// Chỉ chạy khi LIS.LIS_SAMPLE.TAKE_SAMPLE.IS_TUBE_BARCODE_BY_SAMPLE_TYPE = 1 và đủ điều kiện R1;
    /// ngược lại IsTubeMode = false và mọi luồng của form chạy như cũ, không gọi API mới.
    /// </summary>
    public partial class frmSampleInfo : FormBase
    {
        #region TubeBarcode - Declare

        private const string URI_TUBE_SAMPLE_SERVICE_GET = "api/LisSampleService/Get";
        private const string URI_SET_TUBES = "api/LisSample/SetTubes";
        private const string URI_GET_TUBES = "api/LisSample/GetTubes";

        private const int TUBE_FORM_MIN_WIDTH = 780;
        private const int TUBE_GRID_HEIGHT = 170;

        private const string MSG_TUBE_TITLE = "Thông báo";
        private const string MSG_TUBE_UNASSIGNED = "Còn dịch vụ chưa có loại mẫu, vui lòng chọn";
        private const string MSG_TUBE_MAIN_NOT_IN_GROUPS = "Loại mẫu phải là một trong các loại mẫu của Danh sách ống";
        private const string MSG_TUBE_NOT_TAKEN = "Mẫu chưa lấy, chưa có mã ống. Vui lòng lưu lấy mẫu trước khi in barcode";
        private const string MSG_TUBE_SET_FAILED_SAVE = "Không cấp được mã ống. Vui lòng bấm In barcode để cấp lại";
        private const string MSG_TUBE_SET_FAILED_PRINT = "Không cấp được mã ống, đã in tem theo barcode mẫu";
        private const string MSG_TUBE_NONE_CHECKED = "Chưa chọn ống cần in";
        // Cùng thông điệp LIS trả khi gọi api/LisSample/SetTubes sai trạng thái
        private const string MSG_TUBE_SET_NOT_TAKEN = "Mẫu chưa lấy, chưa thể cấp mã ống";
        private const string MSG_TUBE_SET_NOT_APPLICABLE = "Mẫu không áp dụng cấp mã ống theo loại mẫu";

        private enum TubeEnsureResult
        {
            NotApplicable,
            Ok,
            Failed
        }

        /// <summary>Chế độ mã ống: cấu hình bật và đủ điều kiện R1. Tính 1 lần khi tải form.</summary>
        internal bool IsTubeMode { get; private set; }

        private List<LIS_SAMPLE_SERVICE> tubeSampleServices;
        private Dictionary<string, string> tubeHisSampleTypeCodes;
        private List<TubeResultADO> tubeExistingTubes = new List<TubeResultADO>();
        private Dictionary<string, long> tubeManualSampleTypes = new Dictionary<string, long>();
        private TubeBuildResult tubeBuild;
        private bool tubeMainChosenByUser = false;
        private bool isTubeRebuilding = false;
        private TubeEnsureResult? tubeEnsureResultOfSave;
        private string tubeEnsureMessageOfSave;

        private GridControl gridControlTube;
        private GridView gridViewTube;
        private LayoutControlItem lciTubeGrid;
        private RepositoryItemCheckEdit repositoryTubePrint;
        private RepositoryItemLookUpEdit repositoryTubeSampleType;
        private RepositoryItemMemoEdit repositoryTubeText;
        private Font tubeBoldFont;

        #endregion

        #region TubeBarcode - Init

        /// <summary>
        /// Gọi trong frmSampleInfo_Load, sau SetControlValue. Cấu hình tắt hoặc không đủ điều kiện R1 thì thoát ngay,
        /// không gọi API nào.
        /// </summary>
        private void InitTubeMode()
        {
            try
            {
                this.IsTubeMode = false;
                if (!this.IsTubeModeAllowedBySample())
                    return;

                this.tubeSampleServices = this.LoadTubeSampleServices();
                if (this.tubeSampleServices == null || this.tubeSampleServices.Count == 0)
                    return;

                this.tubeHisSampleTypeCodes = this.BuildHisSampleTypeCodes(this.tubeSampleServices);
                List<TubeResultADO> tubes = this.GetTubesFromLis(this.sample.ID);
                this.tubeExistingTubes = tubes ?? new List<TubeResultADO>();

                TubeBuildResult build = this.BuildTubes(null);
                bool enable = this.tubeExistingTubes.Count > 0 || build.GroupCount >= 2 || build.WarningCount > 0;
                LogSystem.Info("SampleInfo.InitTubeMode. SampleId=" + this.sample.ID + ", ExistingTubes=" + this.tubeExistingTubes.Count
                    + ", Groups=" + build.GroupCount + ", Unassigned=" + build.WarningCount + ", Enable=" + enable);
                if (!enable)
                    return;

                this.tubeBuild = build;
                this.CreateTubeGrid();
                this.IsTubeMode = true;
                if (build.MainSampleTypeId.HasValue)
                    this.ApplyTubeMainSampleType(build.MainSampleTypeId);
                this.BindTubeRows();
                this.UpdateTubeControlState();
                this.cboSampleType.EditValueChanged += this.cboSampleType_TubeEditValueChanged;
            }
            catch (Exception ex)
            {
                LogSystem.Error(ex);
            }
        }

        /// <summary>R1 (1)-(4): cấu hình bật, LIS tự sinh barcode, 1 y lệnh, không phải vi sinh, không phải mẫu gộp</summary>
        private bool IsTubeModeAllowedBySample()
        {
            return LisConfigCFG.IS_TUBE_BARCODE_BY_SAMPLE_TYPE == "1"
                && LisConfigCFG.IS_AUTO_CREATE_BARCODE == "1"
                && (this.sampleList == null || this.sampleList.Count == 0)
                && this.sample != null
                && this.sample.ID > 0
                && this.sample.IS_ANTIBIOTIC_RESISTANCE != 1
                && this.sample.IS_AGGREGATION != 1
                && !this.sample.AGGREGATE_SAMPLE_ID.HasValue;
        }

        private List<LIS_SAMPLE_SERVICE> LoadTubeSampleServices()
        {
            List<LIS_SAMPLE_SERVICE> result = null;
            try
            {
                CommonParam param = new CommonParam();
                LisSampleServiceFilter filter = new LisSampleServiceFilter();
                filter.SAMPLE_ID = this.sample.ID;
                result = new BackendAdapter(param).Get<List<LIS_SAMPLE_SERVICE>>(URI_TUBE_SAMPLE_SERVICE_GET, ApiConsumers.LisConsumer, filter, param);
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
                result = null;
            }
            return result;
        }

        private Dictionary<string, string> BuildHisSampleTypeCodes(List<LIS_SAMPLE_SERVICE> services)
        {
            Dictionary<string, string> result = new Dictionary<string, string>();
            try
            {
                HashSet<string> codes = new HashSet<string>(services.Where(o => o != null && !String.IsNullOrWhiteSpace(o.SERVICE_CODE)).Select(o => o.SERVICE_CODE));
                List<V_HIS_SERVICE> hisServices = BackendDataWorker.Get<V_HIS_SERVICE>();
                if (hisServices == null) return result;
                foreach (var item in hisServices)
                {
                    if (item == null || String.IsNullOrWhiteSpace(item.SERVICE_CODE) || !codes.Contains(item.SERVICE_CODE)) continue;
                    if (!result.ContainsKey(item.SERVICE_CODE))
                        result.Add(item.SERVICE_CODE, item.SAMPLE_TYPE_CODE);
                }
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
            }
            return result;
        }

        private LIS_SAMPLE_TYPE GetTubeSampleTypeFromCache(long id)
        {
            try
            {
                List<LIS_SAMPLE_TYPE> all = BackendDataWorker.Get<LIS_SAMPLE_TYPE>();
                return all != null ? all.FirstOrDefault(o => o != null && o.ID == id) : null;
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
                return null;
            }
        }

        private TubeBuildResult BuildTubes(long? requestedMainSampleTypeId)
        {
            Dictionary<long, bool> printState = null;
            if (this.tubeBuild != null)
            {
                printState = new Dictionary<long, bool>();
                foreach (var row in this.tubeBuild.Rows.Where(o => !o.IsWarning && o.SampleTypeId.HasValue))
                {
                    if (!printState.ContainsKey(row.SampleTypeId.Value))
                        printState.Add(row.SampleTypeId.Value, row.IsPrint);
                }
            }
            return TubeGroupingProcessor.Build(
                this.tubeSampleServices,
                this.tubeHisSampleTypeCodes,
                this.sampleTypes,
                this.GetTubeSampleTypeFromCache,
                this.tubeExistingTubes,
                this.tubeManualSampleTypes,
                requestedMainSampleTypeId,
                this.scanTime.HasValue,
                printState);
        }

        #endregion

        #region TubeBarcode - Grid

        /// <summary>Dựng bảng "Danh sách ống" lúc chạy, chèn dưới ô Nơi nhận KQ, nới form</summary>
        private void CreateTubeGrid()
        {
            this.repositoryTubePrint = new RepositoryItemCheckEdit();
            this.repositoryTubePrint.AutoHeight = false;

            this.repositoryTubeSampleType = new RepositoryItemLookUpEdit();
            this.repositoryTubeSampleType.AutoHeight = false;
            this.repositoryTubeSampleType.ValueMember = "ID";
            this.repositoryTubeSampleType.DisplayMember = "SAMPLE_TYPE_NAME";
            this.repositoryTubeSampleType.NullText = "Chọn loại mẫu";
            this.repositoryTubeSampleType.ShowHeader = false;
            this.repositoryTubeSampleType.Columns.Add(new LookUpColumnInfo("SAMPLE_TYPE_CODE", "", 70));
            this.repositoryTubeSampleType.Columns.Add(new LookUpColumnInfo("SAMPLE_TYPE_NAME", "", 200));
            this.repositoryTubeSampleType.PopupWidth = 300;
            this.repositoryTubeSampleType.TextEditStyle = TextEditStyles.Standard;
            this.repositoryTubeSampleType.SearchMode = SearchMode.AutoFilter;

            this.repositoryTubeText = new RepositoryItemMemoEdit();
            this.repositoryTubeText.ReadOnly = true;

            this.gridControlTube = new GridControl();
            this.gridViewTube = new GridView(this.gridControlTube);
            this.gridControlTube.Name = "gridControlTube";
            this.gridControlTube.MainView = this.gridViewTube;
            this.gridControlTube.RepositoryItems.AddRange(new RepositoryItem[] { this.repositoryTubePrint, this.repositoryTubeSampleType, this.repositoryTubeText });

            this.gridViewTube.Name = "gridViewTube";
            this.gridViewTube.OptionsView.ShowGroupPanel = false;
            this.gridViewTube.OptionsView.ShowIndicator = false;
            this.gridViewTube.OptionsView.ColumnAutoWidth = true;
            this.gridViewTube.OptionsView.RowAutoHeight = true;
            this.gridViewTube.OptionsCustomization.AllowFilter = false;
            this.gridViewTube.OptionsCustomization.AllowSort = false;
            this.gridViewTube.OptionsCustomization.AllowGroup = false;
            this.gridViewTube.OptionsMenu.EnableColumnMenu = false;
            this.gridViewTube.OptionsDetail.EnableMasterViewMode = false;
            this.gridViewTube.OptionsBehavior.EditorShowMode = DevExpress.Utils.EditorShowMode.MouseDown;

            this.gridViewTube.Columns.Add(this.CreateTubeColumn("IsPrint", "In", 35, 0, this.repositoryTubePrint));
            this.gridViewTube.Columns.Add(this.CreateTubeColumn("SampleTypeId", "Loại mẫu", 130, 1, this.repositoryTubeSampleType));
            this.gridViewTube.Columns.Add(this.CreateTubeColumn("TubeText", "Ống", 110, 2, null));
            this.gridViewTube.Columns.Add(this.CreateTubeColumn("ServiceNames", "Xét nghiệm", 280, 3, this.repositoryTubeText));
            this.gridViewTube.Columns.Add(this.CreateTubeColumn("Barcode", "Mã ống", 95, 4, null));

            this.gridViewTube.ShowingEditor += this.gridViewTube_ShowingEditor;
            this.gridViewTube.CustomColumnDisplayText += this.gridViewTube_CustomColumnDisplayText;
            this.gridViewTube.RowCellStyle += this.gridViewTube_RowCellStyle;
            this.gridViewTube.CellValueChanged += this.gridViewTube_CellValueChanged;

            int oldHeight = this.Height;
            int oldWidth = this.Width;
            this.layoutControl1.BeginUpdate();
            try
            {
                this.lciTubeGrid = this.layoutControlGroup1.AddItem("Danh sách ống:", this.gridControlTube, this.layoutControlItem11, InsertType.Bottom);
                this.lciTubeGrid.Name = "lciTubeGrid";
                this.lciTubeGrid.TextLocation = DevExpress.Utils.Locations.Top;
                this.lciTubeGrid.SizeConstraintsType = SizeConstraintsType.Custom;
                this.lciTubeGrid.MinSize = new Size(200, TUBE_GRID_HEIGHT);
                this.lciTubeGrid.MaxSize = new Size(0, 0);
            }
            finally
            {
                this.layoutControl1.EndUpdate();
            }

            int newWidth = Math.Max(oldWidth, TUBE_FORM_MIN_WIDTH);
            int newHeight = oldHeight + TUBE_GRID_HEIGHT + 20;
            this.Size = new Size(newWidth, newHeight);
            // Form đã được căn giữa (OnLoad) trước khi nới: dời lại để giữ tâm và nằm trong màn hình
            try
            {
                Rectangle area = Screen.FromControl(this).WorkingArea;
                int left = this.Left - (newWidth - oldWidth) / 2;
                int top = this.Top - (newHeight - oldHeight) / 2;
                left = Math.Max(area.Left, Math.Min(left, area.Right - newWidth));
                top = Math.Max(area.Top, Math.Min(top, area.Bottom - newHeight));
                this.Location = new Point(left, top);
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
            }
        }

        private GridColumn CreateTubeColumn(string fieldName, string caption, int width, int visibleIndex, RepositoryItem editor)
        {
            GridColumn col = new GridColumn();
            col.FieldName = fieldName;
            col.Caption = caption;
            col.Name = "colTube" + fieldName;
            col.Width = width;
            col.Visible = true;
            col.VisibleIndex = visibleIndex;
            col.OptionsColumn.AllowSort = DevExpress.Utils.DefaultBoolean.False;
            col.OptionsFilter.AllowFilter = false;
            if (editor != null)
                col.ColumnEdit = editor;
            // Chỉ cột In và Loại mẫu (dòng cảnh báo) được sửa
            if (fieldName != "IsPrint" && fieldName != "SampleTypeId")
                col.OptionsColumn.AllowEdit = false;
            return col;
        }

        private void BindTubeRows()
        {
            if (this.gridControlTube == null || this.tubeBuild == null) return;
            // Dòng cảnh báo chỉ được chọn loại mẫu đang hoạt động (LIS kiểm tra khi cấp mã).
            // Tên loại mẫu của các ống (kể cả loại mẫu đã khóa sau khi cấp) hiện qua CustomColumnDisplayText.
            this.repositoryTubeSampleType.DataSource = this.sampleTypes != null
                ? this.sampleTypes.Where(o => o != null && o.IS_ACTIVE == 1).ToList()
                : new List<LIS_SAMPLE_TYPE>();
            this.gridControlTube.DataSource = null;
            this.gridControlTube.DataSource = this.tubeBuild.Rows;
        }

        private void gridViewTube_ShowingEditor(object sender, System.ComponentModel.CancelEventArgs e)
        {
            try
            {
                TubeRowADO row = this.gridViewTube.GetFocusedRow() as TubeRowADO;
                GridColumn col = this.gridViewTube.FocusedColumn;
                if (row == null || col == null)
                {
                    e.Cancel = true;
                    return;
                }
                if (col.FieldName == "SampleTypeId")
                    e.Cancel = !row.IsWarning;
                else if (col.FieldName == "IsPrint")
                    e.Cancel = row.IsWarning;
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
            }
        }

        /// <summary>Cột Loại mẫu của các ống: hiện tên loại mẫu của ống (không phụ thuộc danh sách chọn chỉ gồm loại mẫu đang hoạt động)</summary>
        private void gridViewTube_CustomColumnDisplayText(object sender, CustomColumnDisplayTextEventArgs e)
        {
            try
            {
                if (e.Column == null || e.Column.FieldName != "SampleTypeId" || e.ListSourceRowIndex < 0 || this.tubeBuild == null) return;
                if (e.ListSourceRowIndex >= this.tubeBuild.Rows.Count) return;
                TubeRowADO row = this.tubeBuild.Rows[e.ListSourceRowIndex];
                if (row != null && !row.IsWarning)
                    e.DisplayText = row.SampleTypeName ?? row.SampleTypeCode ?? "";
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
            }
        }

        private void gridViewTube_RowCellStyle(object sender, RowCellStyleEventArgs e)
        {
            try
            {
                TubeRowADO row = this.gridViewTube.GetRow(e.RowHandle) as TubeRowADO;
                if (row == null) return;
                if (row.IsWarning)
                {
                    e.Appearance.BackColor = Color.LightYellow;
                    e.Appearance.ForeColor = Color.Maroon;
                }
                else if (row.IsMain)
                {
                    if (this.tubeBoldFont == null)
                        this.tubeBoldFont = new Font(e.Appearance.Font, FontStyle.Bold);
                    e.Appearance.Font = this.tubeBoldFont;
                }
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
            }
        }

        /// <summary>Chọn loại mẫu cho dòng cảnh báo: dịch vụ gộp vào ống cùng loại. Dựng lại bảng sau sự kiện (BeginInvoke).</summary>
        private void gridViewTube_CellValueChanged(object sender, CellValueChangedEventArgs e)
        {
            try
            {
                if (e.Column == null || e.Column.FieldName != "SampleTypeId") return;
                TubeRowADO row = this.gridViewTube.GetRow(e.RowHandle) as TubeRowADO;
                if (row == null || !row.IsWarning || row.ServiceCodes == null || row.ServiceCodes.Count == 0) return;
                if (e.Value == null) return;
                long sampleTypeId = Convert.ToInt64(e.Value);
                if (sampleTypeId <= 0) return;
                this.tubeManualSampleTypes[row.ServiceCodes[0]] = sampleTypeId;
                this.BeginInvoke(new Action(() => this.RebuildTubeRows()));
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
            }
        }

        private void cboSampleType_TubeEditValueChanged(object sender, EventArgs e)
        {
            try
            {
                if (!this.IsTubeMode || this.isTubeRebuilding) return;
                this.tubeMainChosenByUser = true;
                this.RebuildTubeRows();
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
            }
        }

        private void RebuildTubeRows()
        {
            if (!this.IsTubeMode) return;
            this.isTubeRebuilding = true;
            try
            {
                long? requestedMain = null;
                if (this.tubeMainChosenByUser && this.cboSampleType.EditValue != null)
                    requestedMain = Convert.ToInt64(this.cboSampleType.EditValue);
                this.tubeBuild = this.BuildTubes(requestedMain);
                if (!this.tubeMainChosenByUser && this.tubeBuild.MainSampleTypeId.HasValue)
                    this.ApplyTubeMainSampleType(this.tubeBuild.MainSampleTypeId);
                this.BindTubeRows();
            }
            catch (Exception ex)
            {
                LogSystem.Error(ex);
            }
            finally
            {
                this.isTubeRebuilding = false;
            }
        }

        /// <summary>Ô Loại mẫu phía trên = loại mẫu của ống chính</summary>
        private void ApplyTubeMainSampleType(long? sampleTypeId)
        {
            bool old = this.isTubeRebuilding;
            this.isTubeRebuilding = true;
            try
            {
                if (sampleTypeId.HasValue && (this.cboSampleType.EditValue == null || Convert.ToInt64(this.cboSampleType.EditValue) != sampleTypeId.Value))
                    this.cboSampleType.EditValue = sampleTypeId.Value;
            }
            finally
            {
                this.isTubeRebuilding = old;
            }
        }

        /// <summary>Mẫu đã có ống: khóa ô Loại mẫu (đổi ống chính sẽ đổi mã đã dán). Chưa lấy mẫu: chưa cho in (R9).</summary>
        private void UpdateTubeControlState()
        {
            bool hasTubes = this.tubeExistingTubes != null && this.tubeExistingTubes.Count > 0;
            this.cboSampleType.ReadOnly = hasTubes;
            this.txtSampleTypeCode.ReadOnly = hasTubes;
            this.txtBarcode.ReadOnly = true;
            if (!this.IsTubeSampleTaken())
                this.btnPrint.Enabled = false;
        }

        private bool IsTubeSampleTaken()
        {
            return this.sample != null
                && this.sample.SAMPLE_STT_ID != IMSys.DbConfig.LIS_RS.LIS_SAMPLE_STT.ID__CHUA_LM
                && this.sample.SAMPLE_STT_ID != IMSys.DbConfig.LIS_RS.LIS_SAMPLE_STT.ID__TU_CHOI;
        }

        private void PostTubeEditor()
        {
            try
            {
                if (this.gridViewTube != null)
                {
                    this.gridViewTube.PostEditor();
                    this.gridViewTube.CloseEditor();
                    this.gridViewTube.UpdateCurrentRow();
                }
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
            }
        }

        private void FocusFirstTubeWarningRow()
        {
            try
            {
                if (this.gridViewTube == null || this.tubeBuild == null) return;
                int index = this.tubeBuild.Rows.FindIndex(o => o.IsWarning);
                if (index < 0) return;
                this.gridViewTube.FocusedRowHandle = this.gridViewTube.GetRowHandle(index);
                this.gridViewTube.FocusedColumn = this.gridViewTube.Columns["SampleTypeId"];
                this.gridControlTube.Focus();
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
            }
        }

        #endregion

        #region TubeBarcode - Save

        /// <summary>
        /// Gọi đầu ProcessSave khi IsTubeMode. Còn dịch vụ chưa khai loại mẫu (không phải chế độ máy quét) thì chặn lưu.
        /// </summary>
        private bool ValidateTubesBeforeSave()
        {
            this.tubeEnsureResultOfSave = null;
            this.tubeEnsureMessageOfSave = null;
            this.PostTubeEditor();
            // Chế độ ống: không gửi barcode khác barcode hiện tại của mẫu (api/LisSample/Sample vẫn đổi được barcode).
            // Ô barcode vốn chỉ đọc vì chế độ ống yêu cầu IS_AUTO_CREATE_BARCODE = 1; đây là chặn phòng hờ.
            if (this.sample != null && !String.IsNullOrWhiteSpace(this.sample.BARCODE)
                && !String.Equals((this.txtBarcode.Text ?? "").Trim(), this.sample.BARCODE, StringComparison.Ordinal))
            {
                LogSystem.Warn("SampleInfo che do ong: o barcode khac barcode mau, tra ve barcode mau. SampleId=" + this.sample.ID);
                this.txtBarcode.Text = this.sample.BARCODE;
            }
            if (this.tubeBuild == null) return true;
            if (this.tubeBuild.WarningCount > 0)
            {
                WaitingManager.Hide();
                XtraMessageBox.Show(MSG_TUBE_UNASSIGNED, MSG_TUBE_TITLE);
                this.FocusFirstTubeWarningRow();
                return false;
            }
            if (this.tubeBuild.GroupCount >= 2 && !this.tubeBuild.IsMainInGroups)
            {
                WaitingManager.Hide();
                XtraMessageBox.Show(MSG_TUBE_MAIN_NOT_IN_GROUPS, MSG_TUBE_TITLE);
                return false;
            }
            return true;
        }

        /// <summary>Gọi trong ProcessSave sau khi api/LisSample/Sample thành công: cấp mã ống. Lỗi thì không hoàn tác việc lấy mẫu.</summary>
        private void SetTubesAfterSave()
        {
            try
            {
                string message;
                this.tubeEnsureResultOfSave = this.EnsureTubes(out message);
                this.tubeEnsureMessageOfSave = message;
            }
            catch (Exception ex)
            {
                LogSystem.Error(ex);
                this.tubeEnsureResultOfSave = TubeEnsureResult.Failed;
            }
        }

        /// <summary>Sau khi bấm Lưu: cấp mã ống lỗi thì báo 1 lần</summary>
        private void ShowTubeWarningAfterSave()
        {
            try
            {
                if (this.tubeEnsureResultOfSave == TubeEnsureResult.Failed)
                    this.ShowTubeWarning(MSG_TUBE_SET_FAILED_SAVE, this.tubeEnsureMessageOfSave);
                this.tubeEnsureResultOfSave = null;
                this.tubeEnsureMessageOfSave = null;
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
            }
        }

        private void ShowTubeWarning(string message, string detail)
        {
            WaitingManager.Hide();
            string text = String.IsNullOrWhiteSpace(detail) ? message : (message + ". " + detail);
            XtraMessageBox.Show(text, MSG_TUBE_TITLE);
        }

        /// <summary>
        /// Bảo đảm mọi dịch vụ đã có ống: thiếu thì gọi api/LisSample/SetTubes (LIS giữ mã đã cấp, chỉ cấp mã cho ống mới).
        /// NotApplicable: mẫu chỉ còn 1 loại mẫu -> in như cũ. Failed: lỗi gọi API hoặc backend chưa có API.
        /// </summary>
        private TubeEnsureResult EnsureTubes(out string message)
        {
            message = null;
            this.PostTubeEditor();
            if (this.tubeBuild == null || this.tubeBuild.GroupCount < 2)
                return TubeEnsureResult.NotApplicable;

            if (!this.tubeBuild.HasServiceWithoutTube
                && this.tubeBuild.Rows.Where(o => !o.IsWarning).All(o => !String.IsNullOrWhiteSpace(o.Barcode)))
                return TubeEnsureResult.Ok;

            if (!this.tubeBuild.IsMainInGroups)
            {
                message = MSG_TUBE_MAIN_NOT_IN_GROUPS;
                return TubeEnsureResult.Failed;
            }

            // LIS chỉ cấp mã ống cho mẫu Đã lấy mẫu hoặc Đã chấp nhận: trạng thái khác thì không gọi API
            if (this.sample.SAMPLE_STT_ID != IMSys.DbConfig.LIS_RS.LIS_SAMPLE_STT.ID__DA_LM
                && this.sample.SAMPLE_STT_ID != IMSys.DbConfig.LIS_RS.LIS_SAMPLE_STT.ID__CHAP_NHAN)
            {
                message = this.sample.SAMPLE_STT_ID == IMSys.DbConfig.LIS_RS.LIS_SAMPLE_STT.ID__CHUA_LM
                    ? MSG_TUBE_SET_NOT_TAKEN
                    : MSG_TUBE_SET_NOT_APPLICABLE;
                LogSystem.Info("SampleInfo.SetTubes bo qua vi trang thai mau. SampleId=" + this.sample.ID + ", SAMPLE_STT_ID=" + this.sample.SAMPLE_STT_ID);
                return TubeEnsureResult.Failed;
            }

            TubeSetInputADO input = new TubeSetInputADO();
            input.SampleId = this.sample.ID;
            input.MainSampleTypeId = this.tubeBuild.MainSampleTypeId.Value;
            input.Groups = TubeGroupingProcessor.BuildGroupInputs(this.tubeBuild);

            CommonParam param = new CommonParam();
            List<TubeResultADO> rs = null;
            try
            {
                LogSystem.Info("SampleInfo.SetTubes. SampleId=" + input.SampleId + ", MainSampleTypeId=" + input.MainSampleTypeId + ", Groups=" + input.Groups.Count);
                rs = new BackendAdapter(param).Post<List<TubeResultADO>>(URI_SET_TUBES, ApiConsumers.LisConsumer, input, param);
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
                rs = null;
            }
            message = this.GetTubeParamMessage(param);
            if (rs == null)
            {
                LogSystem.Warn("SampleInfo.SetTubes that bai. SampleId=" + input.SampleId);
                return TubeEnsureResult.Failed;
            }

            this.tubeExistingTubes = rs.Where(o => o != null && o.SampleId == this.sample.ID).ToList();
            this.RebuildTubeRows();
            this.UpdateTubeControlState();
            if (this.tubeBuild.HasServiceWithoutTube
                || this.tubeBuild.Rows.Where(o => !o.IsWarning).Any(o => String.IsNullOrWhiteSpace(o.Barcode)))
            {
                LogSystem.Warn("SampleInfo.SetTubes tra ve thieu ma ong. SampleId=" + input.SampleId);
                return TubeEnsureResult.Failed;
            }
            return TubeEnsureResult.Ok;
        }

        private List<TubeResultADO> GetTubesFromLis(long sampleId)
        {
            try
            {
                CommonParam param = new CommonParam();
                TubeGetInputADO input = new TubeGetInputADO();
                input.SampleIds = new List<long> { sampleId };
                List<TubeResultADO> rs = new BackendAdapter(param).Post<List<TubeResultADO>>(URI_GET_TUBES, ApiConsumers.LisConsumer, input, param);
                if (rs == null)
                {
                    LogSystem.Warn("SampleInfo.GetTubes tra ve null. SampleId=" + sampleId);
                    return null;
                }
                return rs.Where(o => o != null && o.SampleId == sampleId).ToList();
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
                return null;
            }
        }

        private string GetTubeParamMessage(CommonParam param)
        {
            try
            {
                if (param != null && param.Messages != null && param.Messages.Count > 0)
                    return String.Join(". ", param.Messages.Where(o => !String.IsNullOrWhiteSpace(o)).Distinct());
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
            }
            return null;
        }

        #endregion

        #region TubeBarcode - Print

        /// <summary>
        /// Gọi đầu onClickBtnPrintBarCode khi IsTubeMode. Trả về true khi đã xử lý (đã in theo ống hoặc đã chặn);
        /// false để chạy tiếp luồng in tem chung cũ (mẫu chỉ còn 1 loại mẫu, hoặc cấp mã lỗi -> in tem theo barcode mẫu,
        /// khi đó warning khác null để báo sau khi in).
        /// </summary>
        private bool PrintTubes(ref string warning)
        {
            this.PostTubeEditor();
            if (this.tubeBuild == null) return false;
            if (this.tubeBuild.WarningCount > 0)
            {
                WaitingManager.Hide();
                XtraMessageBox.Show(MSG_TUBE_UNASSIGNED, MSG_TUBE_TITLE);
                this.FocusFirstTubeWarningRow();
                return true;
            }
            if (this.tubeBuild.GroupCount < 2)
                return false;
            if (!this.IsTubeSampleTaken())
            {
                WaitingManager.Hide();
                XtraMessageBox.Show(MSG_TUBE_NOT_TAKEN, MSG_TUBE_TITLE);
                return true;
            }

            TubeEnsureResult result;
            string message = null;
            if (this.IsSaveAndPrint && this.tubeEnsureResultOfSave.HasValue)
            {
                // Lưu in: đã cấp mã ngay sau khi lưu, không gọi lại để chỉ báo lỗi 1 lần
                result = this.tubeEnsureResultOfSave.Value;
                message = this.tubeEnsureMessageOfSave;
            }
            else
            {
                result = this.EnsureTubes(out message);
            }
            this.tubeEnsureResultOfSave = null;
            this.tubeEnsureMessageOfSave = null;

            if (result == TubeEnsureResult.NotApplicable)
                return false;
            if (result == TubeEnsureResult.Failed)
            {
                warning = String.IsNullOrWhiteSpace(message) ? MSG_TUBE_SET_FAILED_PRINT : (MSG_TUBE_SET_FAILED_PRINT + ". " + message);
                return false;
            }

            List<TubeRowADO> tubes = this.tubeBuild.Rows.Where(o => !o.IsWarning && o.IsPrint && !String.IsNullOrWhiteSpace(o.Barcode)).ToList();
            if (tubes.Count == 0)
            {
                WaitingManager.Hide();
                XtraMessageBox.Show(MSG_TUBE_NONE_CHECKED, MSG_TUBE_TITLE);
                return true;
            }

            if (LisConfigCFG.PRINT_BARCODE_BY_BARTENDER == "1")
            {
                this.PrintTubesByBartender(tubes);
            }
            else
            {
                Inventec.Common.RichEditor.RichEditorStore richEditorMain = new Inventec.Common.RichEditor.RichEditorStore(HIS.Desktop.ApiConsumer.ApiConsumers.SarConsumer, HIS.Desktop.LocalStorage.ConfigSystem.ConfigSystems.URI_API_SAR, Inventec.Desktop.Common.LanguageManager.LanguageManager.GetLanguage(), HIS.Desktop.LocalStorage.Location.PrintStoreLocation.PrintTemplatePath);
                richEditorMain.RunPrintTemplate(MPS.Processor.Mps000077.PDO.Mps000077PDO.PrintTypeCode.Mps000077, (printTypeCode, fileName) => this.DelegateRunPrinterTubes(printTypeCode, fileName, tubes));
            }
            return true;
        }

        /// <summary>
        /// Mps000077: chọn file mẫu 1 lần, mỗi ống 1 tem. Nhiều tem hoặc Lưu in thì in thẳng; 1 tem thì xem trước như cũ.
        /// </summary>
        private bool DelegateRunPrinterTubes(string printTypeCode, string fileName, List<TubeRowADO> tubes)
        {
            bool result = true;
            try
            {
                HisServiceReqViewFilter serviceReqViewFilter = new HisServiceReqViewFilter();
                serviceReqViewFilter.SERVICE_REQ_CODE = this.sample.SERVICE_REQ_CODE;
                var serviceReqs = new BackendAdapter(new CommonParam()).Get<List<V_HIS_SERVICE_REQ>>("api/HisServiceReq/GetView", ApiConsumers.MosConsumer, serviceReqViewFilter, null);
                V_HIS_SERVICE_REQ serviceReq = serviceReqs != null ? serviceReqs.FirstOrDefault() : null;

                LisSampleViewFilter sampleFilter = new LisSampleViewFilter();
                sampleFilter.ID = this.sample.ID;
                List<V_LIS_SAMPLE> samples = new BackendAdapter(new CommonParam()).Get<List<V_LIS_SAMPLE>>("api/LisSample/GetView", ApiConsumers.LisConsumer, sampleFilter, null);
                V_LIS_SAMPLE print = samples != null ? samples.FirstOrDefault() : null;
                if (print == null) print = this.sample;

                LisSampleServiceViewFilter sampleServiceFilter = new LisSampleServiceViewFilter();
                sampleServiceFilter.SAMPLE_ID = this.sample.ID;
                List<V_LIS_SAMPLE_SERVICE> sampleServices = new BackendAdapter(new CommonParam()).Get<List<V_LIS_SAMPLE_SERVICE>>("api/LisSampleService/GetView", ApiConsumers.LisConsumer, sampleServiceFilter, null);

                string printerName = "";
                if (GlobalVariables.dicPrinter.ContainsKey(printTypeCode))
                {
                    printerName = GlobalVariables.dicPrinter[printTypeCode];
                }
                bool printNow = this.IsSaveAndPrint || tubes.Count > 1;
                foreach (var tube in tubes)
                {
                    V_LIS_SAMPLE label = TubeGroupingProcessor.BuildTubeLabelSample(print, tube);
                    List<V_LIS_SAMPLE_SERVICE> labelServices = TubeGroupingProcessor.FilterServicesForTube(sampleServices, tube);
                    MPS.Processor.Mps000077.PDO.Mps000077PDO pdo = new MPS.Processor.Mps000077.PDO.Mps000077PDO(label, serviceReq, labelServices);
                    MPS.ProcessorBase.Core.PrintData printData = new MPS.ProcessorBase.Core.PrintData(printTypeCode, fileName, pdo,
                        printNow ? MPS.ProcessorBase.PrintConfig.PreviewType.PrintNow : MPS.ProcessorBase.PrintConfig.PreviewType.ShowDialog, printerName);
                    if (!MPS.MpsPrinter.Run(printData))
                        result = false;
                }

                if (!this.IsSaveAndPrint && chkCloseAfterPrint.Checked)
                    this.Close();
            }
            catch (Exception ex)
            {
                LogSystem.Error(ex);
                result = false;
            }
            return result;
        }

        /// <summary>BarTender: mỗi ống 1 lần in, với mã ống và mã, tên loại mẫu của ống</summary>
        private void PrintTubesByBartender(List<TubeRowADO> tubes)
        {
            try
            {
                if (!StartAppPrintBartenderProcessor.OpenAppPrintBartender())
                {
                    LogSystem.Warn("Khong mo duoc APP Print Bartender");
                    return;
                }
                BartenderPrintClientManager client = new BartenderPrintClientManager();
                foreach (var tube in tubes)
                {
                    try
                    {
                        V_LIS_SAMPLE label = TubeGroupingProcessor.BuildTubeLabelSample(this.sample, tube);
                        ClientPrintADO ado = this.BuildTubeBartenderAdo(label);
                        bool success = client.BartenderPrint(ado);
                        if (!success)
                        {
                            LogSystem.Error("In barcode Bartender theo ong that bai. Check log BartenderPrint. SampleId=" + this.sample.ID);
                        }
                    }
                    catch (Exception exTube)
                    {
                        LogSystem.Error(exTube);
                    }
                }
            }
            catch (Exception ex)
            {
                LogSystem.Error(ex);
            }
        }

        /// <summary>Cùng các trường như PrintBarcodeByBartender, lấy từ dữ liệu tem của ống</summary>
        private ClientPrintADO BuildTubeBartenderAdo(V_LIS_SAMPLE label)
        {
            ClientPrintADO ado = new ClientPrintADO();
            ado.Barcode = label.BARCODE;
            if (label.DOB.HasValue)
            {
                ado.DobYear = label.DOB.Value.ToString().Substring(0, 4);
                ado.DobAge = MPS.AgeUtil.CalculateFullAge(label.DOB.Value);
            }
            ado.ExecuteRoomCode = label.EXECUTE_ROOM_CODE;
            ado.ExecuteRoomName = label.EXECUTE_ROOM_NAME ?? "";
            ado.ExecuteRoomName_Unsign = Inventec.Common.String.Convert.UnSignVNese(label.EXECUTE_ROOM_NAME ?? "");
            ado.GenderName = (!String.IsNullOrWhiteSpace(label.GENDER_CODE)) ? (label.GENDER_CODE == "01" ? "Nữ" : "Nam") : "";
            ado.GenderName_Unsign = Inventec.Common.String.Convert.UnSignVNese(ado.GenderName);
            ado.PatientCode = label.PATIENT_CODE ?? "";
            ado.SampleTypeCode = label.SAMPLE_TYPE_CODE;
            ado.SampleTypeName = label.SAMPLE_TYPE_NAME;
            ado.PrintTime = Inventec.Common.DateTime.Convert.TimeNumberToTimeString(Inventec.Common.DateTime.Get.Now() ?? 0);
            List<string> name = new List<string>();
            if (!String.IsNullOrWhiteSpace(label.LAST_NAME))
            {
                name.Add(label.LAST_NAME);
            }
            if (!String.IsNullOrWhiteSpace(label.FIRST_NAME))
            {
                name.Add(label.FIRST_NAME);
            }
            ado.PatientName = String.Join(" ", name);
            ado.PatientName_Unsign = Inventec.Common.String.Convert.UnSignVNese(ado.PatientName);
            ado.RequestDepartmentCode = label.REQUEST_DEPARTMENT_CODE ?? "";
            ado.RequestDepartmentName = label.REQUEST_DEPARTMENT_NAME ?? "";
            ado.RequestDepartmentName_Unsign = Inventec.Common.String.Convert.UnSignVNese(ado.RequestDepartmentName);
            ado.ServiceReqCode = label.SERVICE_REQ_CODE ?? "";
            ado.TreatmentCode = label.TREATMENT_CODE;
            ado.RequestRoomName = label.REQUEST_ROOM_NAME;
            ado.RequestRoomCode = label.REQUEST_ROOM_CODE;
            ado.RequestRoomName_Unsign = Inventec.Common.String.Convert.UnSignVNese(ado.RequestRoomName);
            ado.SampleTime = Inventec.Common.DateTime.Convert.TimeNumberToTimeString(label.SAMPLE_TIME ?? 0);
            ado.ResultTime = Inventec.Common.DateTime.Convert.TimeNumberToTimeString(label.RESULT_TIME ?? 0);
            ado.AppointmentTime = Inventec.Common.DateTime.Convert.TimeNumberToTimeString(label.APPOINTMENT_TIME ?? 0);
            return ado;
        }

        #endregion
    }
}
