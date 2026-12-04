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
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Inventec.Core;
using Inventec.Desktop.Common.Message;
using HIS.Desktop.LocalStorage.ConfigApplication;
using HIS.Desktop.LibraryMessage;
using HIS.Desktop.ApiConsumer;
using DevExpress.Data;
using System.Collections;
using DevExpress.XtraGrid.Views.Base;
using HIS.Desktop.LocalStorage.LocalData;
using MOS.SDO;
using HIS.Desktop.LocalStorage.BackendData;
using Inventec.Common.WebApiClient;
using EMR.Desktop.Plugins.EmrDocumentListAll.ADO;
using Inventec.Common.Controls.EditorLoader;
using DevExpress.XtraEditors;
using HIS.Desktop.Utilities.Extensions;
using System.IO;
using Inventec.Common.SignLibrary.ADO;
using Inventec.Common.SignLibrary;
using HIS.Desktop.LocalStorage.ConfigSystem;
using EMR.EFMODEL.DataModels;
using HIS.Desktop.Plugins.Library.EmrGenerate;
using Inventec.Common.Logging;
using EMR.Filter;
using Inventec.Common.Adapter;
using MOS.EFMODEL.DataModels;
using MOS.Filter;
using EMR.SDO;
using DevExpress.XtraGrid.Views.Grid.ViewInfo;

namespace EMR.Desktop.Plugins.EmrDocumentListAll
{
    public partial class FrmEmrDocumentListAll : HIS.Desktop.Utility.UserControlBase
    {
        #region Declare
        int rowCount = 0;
        int dataTotal = 0;

        /// <summary>
        /// Cot can lay tu V_EMR_DOCUMENT cho man nay (gui qua ColumnParams de backend chi SELECT dung cac cot nay
        /// thay vi D.* ~110 cot). Gom: cot luoi (FieldName), cot nguon cua cot unbound, va cot code dang doc.
        /// Dung them thuoc tinh nao cua dong van ban thi PHAI bo sung vao day, neu khong gia tri se la null.
        /// </summary>
        private static readonly List<string> ViewColumns = new List<string>
        {
            "ID", "TREATMENT_ID", "TREATMENT_CODE", "PATIENT_CODE", "VIR_PATIENT_NAME", "DOB", "IS_HAS_NOT_DAY_DOB", "GENDER_NAME",
            "DOCUMENT_CODE", "DOCUMENT_NAME", "DOCUMENT_TYPE_ID", "DOCUMENT_TYPE_CODE", "DOCUMENT_TYPE_NAME", "DOCUMENT_FILE_TYPE", "MERGE_CODE",
            "CREATE_TIME", "CREATE_DATE", "CREATOR", "MODIFY_TIME", "MODIFIER", "IS_ACTIVE", "IS_DELETE", "IS_OUTSIDE_TREATMENT",
            "NEXT_SIGNER", "REJECTER", "REJECT_REASON", "REJECT_TIME", "COUNT_RESIGN_WAIT", "COUNT_RESIGN_FAILED", "COUNT_RESIGN_SUCCESS",
            "STORE_TIME", "DEPARTMENT_CODE", "CURRENT_DEPARTMENT_CODE", "CURRENT_DEPARTMENT_NAME",
            "RAW_KIND", "PAPER_NAME", "WIDTH", "HEIGHT", "HIS_CODE", "CANCEL_LOGINNAME", "CANCEL_USERNAME", "CANCEL_REASON"
        };

        /// <summary>
        /// 5 cot phieu kho chi co tu script DB EMR_RS 0109 (08/08/2026). KHONG dua vao ViewColumns mac dinh:
        /// vien DB cu (vd 2.412) se ORA-00904, backend nuot loi va tra rong. Chi gui kem khi mo tu kho,
        /// vi che do kho (loc theo ma phieu/kho) von da can DB 0109.
        /// </summary>
        private static readonly List<string> ViewColumnsMediStock = new List<string>
        {
            "EXP_MEST_CODE", "IMP_MEST_CODE", "EXP_MEDI_STOCK_CODE", "IMP_MEDI_STOCK_CODE", "REQ_DEPARTMENT_CODE"
        };

        /// <summary>
        /// DB EMR cua vien co 5 cot phieu kho hay khong (null = chua biet). Xin kem 5 cot ma backend tra rong
        /// roi xin lai khong kem thi co du lieu -> DB chua chay script EMR_RS 0109 -> ghi false, tu do khong xin nua trong phien.
        /// </summary>
        private static bool? mediStockColumnsSupported = null;
        int startPage = 0;
        private string LoggingName = "";
        long roomId = 0;
        long roomTypeId = 0;
        List<EMR.EFMODEL.DataModels.EMR_DOCUMENT_TYPE> documentTypeSelecteds;
        List<HIS_DEPARTMENT> departmentSelecteds;
        Inventec.Desktop.Common.Modules.Module moduleData;

        //3 combo nhom "Phieu kho"
        List<V_HIS_MEDI_STOCK> expMediStockSelecteds;
        List<V_HIS_MEDI_STOCK> impMediStockSelecteds;
        List<HIS_DEPARTMENT> reqDepartmentSelecteds;
        /// <summary>2 = kho (cung quy uoc voi InitStatusChkOtherDocuments)</summary>
        const long ROOM_TYPE_ID__MEDI_STOCK = 2;
        /// <summary>Co danh dau 3 combo kho/khoa vua doi lua chon -> dong dropdown thi tu tim</summary>
        bool warehouseComboDirty = false;
        /// <summary>Danh muc khoa, cache lai de cot "Khoa yeu cau" tren luoi doi ma -> ten</summary>
        List<HIS_DEPARTMENT> allDepartments;


        bool notAutoCompleteZero { get; set; }
        HIS.Desktop.Library.CacheClient.ControlStateWorker controlStateWorker;
        List<HIS.Desktop.Library.CacheClient.ControlStateRDO> currentControlStateRDO;
        const string moduleLink = "EMR.Desktop.Plugins.EmrDocumentListAll";

        private ContextMenuStrip popupMenuGrid;
        private V_EMR_DOCUMENT rightClickRowData;
        #endregion

        #region Construct
        public FrmEmrDocumentListAll()
        {
            InitializeComponent();
            try
            {
                Resources.ResourceLanguageManager.InitResourceLanguageManager();
                LoggingName = Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginName();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        public FrmEmrDocumentListAll(Inventec.Desktop.Common.Modules.Module _moduleData)
            : base(_moduleData)
        {
            try
            {
                InitializeComponent();
                this.moduleData = _moduleData;
                Resources.ResourceLanguageManager.InitResourceLanguageManager();
                LoggingName = Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginName();
                this.roomId = _moduleData.RoomId;
                this.roomTypeId = _moduleData.RoomTypeId;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }
        #endregion

        #region Private method
        
        private List<EMR.EFMODEL.DataModels.EMR_DOCUMENT_TYPE> GetDocumentType()
        {
            List<EMR.EFMODEL.DataModels.EMR_DOCUMENT_TYPE> result = new List<EFMODEL.DataModels.EMR_DOCUMENT_TYPE>();
            try
            {
                CommonParam param = new CommonParam();
                EMR.Filter.EmrDocumentTypeFilter filter = new Filter.EmrDocumentTypeFilter();
                filter.IS_ACTIVE = 1;
                result = new Inventec.Common.Adapter.BackendAdapter(param).Get<List<EMR.EFMODEL.DataModels.EMR_DOCUMENT_TYPE>>("api/EmrDocumentType/Get", ApiConsumers.EmrConsumer, filter, param);

            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            return result;
        }

        private List<HIS_DEPARTMENT> GetDepartment()
        {
            List<HIS_DEPARTMENT> department = new List<HIS_DEPARTMENT>();
            try
            {
                CommonParam param = new CommonParam();
                HisDepartmentFilter filter = new HisDepartmentFilter();
                filter.IS_ACTIVE = 1;

                department = new BackendAdapter(param).Get<List<HIS_DEPARTMENT>>("api/HisDepartment/Get", ApiConsumers.MosConsumer, filter, param);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            return department;
        }

        private void LoadKeysFromlanguage()
        {
            try
            {
                var cultureLang = Inventec.Desktop.Common.LanguageManager.LanguageManager.GetCulture();
                //filter
                this.txtTreatmentCode.Properties.NullValuePrompt = Inventec.Common.Resource.Get.Value(
                   "IVT_LANGUAGE_KEY__UC_EMR_DOCUMENT_LIST__TXT_TREARTMENTCODE",
                   Resources.ResourceLanguageManager.LanguageUCHisBidList,
                   cultureLang);
                this.txtPatientCode.Properties.NullValuePrompt = Inventec.Common.Resource.Get.Value(
                  "IVT_LANGUAGE_KEY__UC_EMR_DOCUMENT_LIST__TXT_PATIENTCODE",
                  Resources.ResourceLanguageManager.LanguageUCHisBidList,
                  cultureLang);
                this.txtKeyWord.Properties.NullValuePrompt = Inventec.Common.Resource.Get.Value(
                    "IVT_LANGUAGE_KEY__UC_EMR_DOCUMENT_LIST__TXT_KEYWORD",
                    Resources.ResourceLanguageManager.LanguageUCHisBidList,
                    cultureLang);
                //this.navBarGroupCreateDate.Caption = Inventec.Common.Resource.Get.Value(
                //    "IVT_LANGUAGE_KEY__UC_EMR_DOCUMENT_LIST__NAV_BAR_CREATE_TIME",
                //    Resources.ResourceLanguageManager.LanguageUCHisBidList,
                //    cultureLang);
                this.navBarGroupCreateDate.Caption = Inventec.Common.Resource.Get.Value(
                   "IVT_LANGUAGE_KEY__UC_EMR_DOCUMENT_LIST__NAV_BAR_CREATE_TIME",
                   Resources.ResourceLanguageManager.LanguageUCHisBidList,
                   cultureLang);
                this.btnRefresh.Text = Inventec.Common.Resource.Get.Value(
                    "IVT_LANGUAGE_KEY__UC_EMR_DOCUMENT_LIST__BTN_REFRESH",
                    Resources.ResourceLanguageManager.LanguageUCHisBidList,
                    cultureLang);
                this.btnSearch.Text = Inventec.Common.Resource.Get.Value(
                    "IVT_LANGUAGE_KEY__UC_EMR_DOCUMENT_LIST__BTN_SEARCH",
                    Resources.ResourceLanguageManager.LanguageUCHisBidList,
                    cultureLang);

                //gridView
                this.GcSTT.Caption = Inventec.Common.Resource.Get.Value(
                    "IVT_LANGUAGE_KEY__UC_EMR_DOCUMENT_LIST__GRID_COLUMN__STT",
                    Resources.ResourceLanguageManager.LanguageUCHisBidList,
                    cultureLang);
                this.GcDispenseCode.Caption = Inventec.Common.Resource.Get.Value(
                    "IVT_LANGUAGE_KEY__UC_EMR_DOCUMENT_LIST__GRID_DOCUMENT_CODE",
                    Resources.ResourceLanguageManager.LanguageUCHisBidList,
                    cultureLang);
                this.GcDispenseTime.Caption = Inventec.Common.Resource.Get.Value(
                    "IVT_LANGUAGE_KEY__UC_EMR_DOCUMENT_LIST__GRID_COLUMN__DISPENSE_TIME",
                    Resources.ResourceLanguageManager.LanguageUCHisBidList,
                    cultureLang);
               
                this.GcCreateTime.Caption = Inventec.Common.Resource.Get.Value(
                    "IVT_LANGUAGE_KEY__UC_EMR_DOCUMENT_LIST__GRID_COLUMN__CREATE_TIME",
                    Resources.ResourceLanguageManager.LanguageUCHisBidList,
                    cultureLang);
                this.GcModifyTime.Caption = Inventec.Common.Resource.Get.Value(
                    "IVT_LANGUAGE_KEY__UC_EMR_DOCUMENT_LIST__GRID_COLUMN__MODIFY_TIME",
                    Resources.ResourceLanguageManager.LanguageUCHisBidList,
                    cultureLang);
                this.GcCreateTime.Caption = Inventec.Common.Resource.Get.Value(
                   "IVT_LANGUAGE_KEY__UC_EMR_DOCUMENT_LIST__GRID_CREATE_TIME_DISPLAY",
                   Resources.ResourceLanguageManager.LanguageUCHisBidList,
                   cultureLang);
                this.GcCreator.Caption = Inventec.Common.Resource.Get.Value(
                   "IVT_LANGUAGE_KEY__UC_EMR_DOCUMENT_LIST__GRID_CREATOR",
                   Resources.ResourceLanguageManager.LanguageUCHisBidList,
                   cultureLang);
                this.GcModifyTime.Caption = Inventec.Common.Resource.Get.Value(
                   "IVT_LANGUAGE_KEY__UC_EMR_DOCUMENT_LIST__GRID_MODIFY_TIME_DISPLAY",
                   Resources.ResourceLanguageManager.LanguageUCHisBidList,
                   cultureLang);
                this.GcModifier.Caption = Inventec.Common.Resource.Get.Value(
                   "IVT_LANGUAGE_KEY__UC_EMR_DOCUMENT_LIST__GRID_MODIFER",
                   Resources.ResourceLanguageManager.LanguageUCHisBidList,
                   cultureLang);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void InitComboSTT(List<StatusADO> data)
        {
            try
            {
                List<ColumnInfo> columnInfos = new List<ColumnInfo>();
                columnInfos.Add(new ColumnInfo("STT_NAME", "", 150, 1));
                ControlEditorADO controlEditorADO = new ControlEditorADO("STT_NAME", "ID", columnInfos, false, 150);
                ControlEditorLoader.Load(cboStatus, data, controlEditorADO);

                //mặc định: chờ ký
                cboStatus.EditValue = 2;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private List<StatusADO> LoadDataToComboStatus()
        {
            List<StatusADO> Result = new List<StatusADO>();
            try
            {
                StatusADO StatusADO_TatCa = new StatusADO();
                StatusADO_TatCa.ID = 0;
                StatusADO_TatCa.STT_NAME = "Tất cả";
                Result.Add(StatusADO_TatCa);

                StatusADO StatusADO_DaKy = new StatusADO();
                StatusADO_DaKy.ID = 1;
                StatusADO_DaKy.STT_NAME = "Đã ký xong";
                Result.Add(StatusADO_DaKy);

                StatusADO StatusADO_DangKy = new StatusADO();
                StatusADO_DangKy.ID = 2;
                StatusADO_DangKy.STT_NAME = "Đang ký";
                Result.Add(StatusADO_DangKy);

                StatusADO StatusADO_BiTuChoi = new StatusADO();
                StatusADO_BiTuChoi.ID = 3;
                StatusADO_BiTuChoi.STT_NAME = "Bị từ chối";
                Result.Add(StatusADO_BiTuChoi);

                StatusADO StatusADO_DaXoa = new StatusADO();
                StatusADO_DaXoa.ID = 4;
                StatusADO_DaXoa.STT_NAME = "Đã xóa";
                Result.Add(StatusADO_DaXoa);
            }
            catch (Exception ex)
            {
                Result = null;
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            return Result;
        }

        private void FillDataToGrid()
        {
            try
            {
                WaitingManager.Show();
                int pagingSize = ucPaging1.pagingGrid != null ? ucPaging1.pagingGrid.PageSize : (int)ConfigApplications.NumPageSize;
                GridPaging(new CommonParam(0, pagingSize));
                CommonParam param = new CommonParam();
                param.Limit = rowCount;
                param.Count = dataTotal;
                ucPaging1.Init(GridPaging, param, pagingSize, this.gridControl1);
                WaitingManager.Hide();

            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
                WaitingManager.Hide();
            }
        }

        private void GridPaging(object param)
        {
            try
            {
                startPage = ((CommonParam)param).Start ?? 0;
                int limit = ((CommonParam)param).Limit ?? 0;
                CommonParam paramCommon = new CommonParam(startPage, limit);
                ApiResultObject<List<EMR.EFMODEL.DataModels.V_EMR_DOCUMENT>> apiResult = null;
                EMR.Filter.EmrDocumentViewFilter filter = new EMR.Filter.EmrDocumentViewFilter();
                SetFilter(ref filter);
                //Log de chan doan o vien: khoang ngay, so dieu kien, so cot gui, trang - KHONG log tu khoa/ma BN
                Inventec.Common.Logging.LogSystem.Info("EmrDocumentListAll.GridPaging.filter: CREATE_DATE " + filter.CREATE_DATE_FROM + "-" + filter.CREATE_DATE_TO
                    + ", DOCUMENT_TYPE_IDs=" + (filter.DOCUMENT_TYPE_IDs == null ? "null" : filter.DOCUMENT_TYPE_IDs.Count.ToString())
                    + ", CURRENT_DEPARTMENT_CODEs=" + (filter.CURRENT_DEPARTMENT_CODEs == null ? "null" : filter.CURRENT_DEPARTMENT_CODEs.Count.ToString())
                    + ", IS_OUTSIDE_TREATMENT=" + filter.IS_OUTSIDE_TREATMENT + ", IS_DELETE=" + filter.IS_DELETE
                    + ", IS_NEXT_SIGNER_NOT_NULL=" + filter.IS_NEXT_SIGNER_NOT_NULL + ", IS_REJECTER_NOT_NULL=" + filter.IS_REJECTER_NOT_NULL
                    + ", KEY_WORD=" + (String.IsNullOrEmpty(filter.KEY_WORD) ? "no" : "yes") + ", TREATMENT_CODE=" + (String.IsNullOrEmpty(filter.TREATMENT_CODE__EXACT) ? "no" : "yes")
                    + ", ColumnParams=" + (filter.ColumnParams == null ? "null" : filter.ColumnParams.Count.ToString()) + ", Start=" + startPage + ", Limit=" + limit);
                System.Diagnostics.Stopwatch swGetView = System.Diagnostics.Stopwatch.StartNew();
                gridView1.BeginUpdate();
                apiResult = new Inventec.Common.Adapter.BackendAdapter
                    (paramCommon).GetRO<List<EMR.EFMODEL.DataModels.V_EMR_DOCUMENT>>
                    ("api/EmrDocument/GetView", ApiConsumers.EmrConsumer, filter, HIS.Desktop.Controls.Session.SessionManager.ActionLostToken, paramCommon);
                swGetView.Stop();
                Inventec.Common.Logging.LogSystem.Info("EmrDocumentListAll.GridPaging.result: " + swGetView.ElapsedMilliseconds + " ms, apiResult=" + (apiResult == null ? "null" : "ok")
                    + ", rows=" + (apiResult == null || apiResult.Data == null ? -1 : apiResult.Data.Count)
                    + ", Count=" + (apiResult == null || apiResult.Param == null ? "null" : apiResult.Param.Count.ToString())
                    + ", HasException=" + (apiResult == null || apiResult.Param == null ? "null" : apiResult.Param.HasException.ToString())
                    + ", BugCodes=" + (apiResult == null || apiResult.Param == null || apiResult.Param.BugCodes == null ? "null" : String.Join(",", apiResult.Param.BugCodes))
                    + ", Messages=" + (apiResult == null || apiResult.Param == null || apiResult.Param.Messages == null ? "null" : String.Join(" | ", apiResult.Param.Messages)));
                //DB EMR chua co 5 cot phieu kho: backend nuot ORA-00904, tra Data=null/Count=0, khong HasException (Bach Mai 2.412, 29/10/2026).
                //Neu da xin kem cot kho ma rong -> xin lai KHONG kem; co du lieu thi ket luan DB chua co cot, khong xin nua trong phien.
                bool askedMediStockColumns = filter.ColumnParams != null && filter.ColumnParams.Count > ViewColumns.Count;
                bool emptyResult = apiResult == null || apiResult.Data == null || apiResult.Data.Count == 0;
                if (askedMediStockColumns && emptyResult && mediStockColumnsSupported != true)
                {
                    filter.ColumnParams = ViewColumns;
                    CommonParam paramRetry = new CommonParam(startPage, limit);
                    var retryResult = new Inventec.Common.Adapter.BackendAdapter(paramRetry).GetRO<List<EMR.EFMODEL.DataModels.V_EMR_DOCUMENT>>
                        ("api/EmrDocument/GetView", ApiConsumers.EmrConsumer, filter, HIS.Desktop.Controls.Session.SessionManager.ActionLostToken, paramRetry);
                    if (retryResult != null && retryResult.Data != null && retryResult.Data.Count > 0)
                    {
                        mediStockColumnsSupported = false;
                        Inventec.Common.Logging.LogSystem.Warn("EmrDocumentListAll.GridPaging: xin kem 5 cot phieu kho thi rong, khong kem thi co " + retryResult.Data.Count
                            + " dong -> DB EMR chua co cot (chua chay script EMR_RS 0109). Tu nay khong xin 5 cot nay nua trong phien; cac cot phieu kho tren luoi se trong.");
                        apiResult = retryResult;
                        paramCommon = paramRetry;
                    }
                }
                else if (askedMediStockColumns && !emptyResult)
                {
                    mediStockColumnsSupported = true;
                }
                if (apiResult != null)
                {
                    var data = apiResult.Data;
                    if (data != null && data.Count > 0)
                    {
                        gridControl1.DataSource = data;
                        rowCount = (data == null ? 0 : data.Count);
                        dataTotal = (apiResult.Param == null ? 0 : apiResult.Param.Count ?? 0);
                    }
                    else
                    {
                        gridControl1.DataSource = null;
                        rowCount = (data == null ? 0 : data.Count);
                        dataTotal = (apiResult.Param == null ? 0 : apiResult.Param.Count ?? 0);
                    }
                }
                else
                {
                    rowCount = 0;
                    dataTotal = 0;
                    gridControl1.DataSource = null;
                }
                gridView1.EndUpdate();

                #region Process has exception
                HIS.Desktop.Controls.Session.SessionManager.ProcessTokenLost(paramCommon);
                #endregion
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
                gridView1.EndUpdate();
            }
        }

        private void SetFilter(ref EMR.Filter.EmrDocumentViewFilter filter)
        {
            try
            {
                filter.ORDER_FIELD = "MODIFY_TIME";
                filter.ORDER_DIRECTION = "DESC";
                //Chi lay dung cac cot man nay dung (xem ViewColumns) -> tang ngoai cua backend khong keo ~110 cot/dong.
                //5 cot phieu kho (chi co tu script EMR_RS 0109, 08/08/2026): xin kem khi mo tu kho va DB chua bi danh dau khong ho tro.
                //DB chua co cot -> backend nuot ORA-00904 tra rong -> GridPaging xin lai khong kem va ghi nho (mediStockColumnsSupported).
                bool withMediStockColumns = IsOpenFromMediStock() && mediStockColumnsSupported != false;
                filter.ColumnParams = withMediStockColumns ? ViewColumns.Concat(ViewColumnsMediStock).ToList() : ViewColumns;

                if (!String.IsNullOrEmpty(txtKeyWord.Text))
                {
                    filter.KEY_WORD = txtKeyWord.Text.Trim();
                }
                if (!String.IsNullOrWhiteSpace(txtTreatmentCode.Text))
                {
                    string code = txtTreatmentCode.Text.Trim();
                    if (code.Length < 12 && !notAutoCompleteZero)
                    {
                        code = string.Format("{0:000000000000}", Convert.ToInt64(code));
                        txtTreatmentCode.Text = code;
                    }
                    filter.TREATMENT_CODE__EXACT = code;
                }
                else if (!String.IsNullOrWhiteSpace(txtPatientCode.Text))
                {
                    string code = txtPatientCode.Text.Trim();
                    if (code.Length < 10 && !notAutoCompleteZero)
                    {
                        code = string.Format("{0:0000000000}", Convert.ToInt64(code));
                        txtPatientCode.Text = code;
                    }
                    filter.PATIENT_CODE__EXACT = code;
                }
               
                if (cboStatus.EditValue != null)
                {
                    long Stt = Int64.Parse(cboStatus.EditValue.ToString());
                    if (Stt == 1)// da ky xong
                    {
                        filter.IS_NEXT_SIGNER_NOT_NULL = false;
                        filter.IS_REJECTER_NOT_NULL = false;
                        filter.IS_DELETE = false;
                    }
                    else if (Stt == 2) // dang ky
                    {
                        filter.IS_REJECTER_NOT_NULL = false;
                        filter.IS_NEXT_SIGNER_NOT_NULL = true;
                        filter.IS_DELETE = false;
                    }
                    else if (Stt == 3) // bi tu choi
                    {
                        filter.IS_REJECTER_NOT_NULL = true;
                        filter.IS_DELETE = false;
                    }
                    else if (Stt == 4) // da xoa
                    {
                        filter.IS_DELETE = true;
                    }
                }

                if (dtCreateTimeFrom.EditValue != null && dtCreateTimeFrom.DateTime != DateTime.MinValue)
                {
                    //Loc theo CREATE_DATE (yyyyMMdd000000) thay vi CREATE_TIME: o ngay tren form la ngay tron nen ket qua
                    //khong doi, nhung EMR_DOCUMENT co index theo CREATE_DATE (EMR_DOCUMENT_INDEX5 tu 2020) con CREATE_TIME
                    //thi khong co index dung dau -> vien du lieu lon bi quet ca bang, mo man cham/treo.
                    filter.CREATE_DATE_FROM = Convert.ToInt64(dtCreateTimeFrom.DateTime.ToString("yyyyMMdd") + "000000");
                }

                if (dtCreateTimeTo.EditValue != null && dtCreateTimeTo.DateTime != DateTime.MinValue)
                {
                    filter.CREATE_DATE_TO = Convert.ToInt64(dtCreateTimeTo.DateTime.ToString("yyyyMMdd") + "000000");
                }

                if (this.documentTypeSelecteds != null && this.documentTypeSelecteds.Count() > 0)
                {
                    filter.DOCUMENT_TYPE_IDs = this.documentTypeSelecteds.Select(o => o.ID).Distinct().ToList();
                }

                if (this.departmentSelecteds != null && this.departmentSelecteds.Count() > 0)
                {
                    filter.CURRENT_DEPARTMENT_CODEs = this.departmentSelecteds.Select(o => o.DEPARTMENT_CODE).Distinct().ToList();
                }
                if(chkOtherDocuments.Checked)
                {
                    filter.IS_OUTSIDE_TREATMENT = true;
                }
                else
                {
                    filter.IS_OUTSIDE_TREATMENT = false;
                }

                //5 dieu kien nhom "Phieu kho". Cac dieu kien DOC LAP nhau (khong dung
                //if/else if nhu khoi Ma dieu tri/Ma benh nhan) va noi AND voi bo loc san co.
                //De trong thi KHONG gan tham so - danh sach rong bi helper hieu la chan sach ket qua.
                if (IsOpenFromMediStock())
                {
                    if (!String.IsNullOrWhiteSpace(txtExpMestCode.Text))
                    {
                        filter.EXP_MEST_CODE__EXACT = NormalizeMestCode(txtExpMestCode);
                    }

                    if (!String.IsNullOrWhiteSpace(txtImpMestCode.Text))
                    {
                        filter.IMP_MEST_CODE__EXACT = NormalizeMestCode(txtImpMestCode);
                    }

                    if (this.expMediStockSelecteds != null && this.expMediStockSelecteds.Count() > 0)
                    {
                        filter.EXP_MEDI_STOCK_CODEs = this.expMediStockSelecteds.Select(o => o.MEDI_STOCK_CODE).Distinct().ToList();
                    }

                    if (this.impMediStockSelecteds != null && this.impMediStockSelecteds.Count() > 0)
                    {
                        filter.IMP_MEDI_STOCK_CODEs = this.impMediStockSelecteds.Select(o => o.MEDI_STOCK_CODE).Distinct().ToList();
                    }

                    if (this.reqDepartmentSelecteds != null && this.reqDepartmentSelecteds.Count() > 0)
                    {
                        filter.REQ_DEPARTMENT_CODEs = this.reqDepartmentSelecteds.Select(o => o.DEPARTMENT_CODE).Distinct().ToList();
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void txtKeyWord_PreviewKeyDown(object sender, PreviewKeyDownEventArgs e)
        {
            try
            {
                if (e.KeyCode == Keys.Enter)
                {
                    btnSearch_Click(null, null);
                    FillDataToGrid();
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }
        public void BtnRefreshs()
        {
            try
            {
                if (btnRefresh.Enabled)
                {
                    btnRefresh_Click(null, null);
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }

        }
        public void BtnSearch()
        {
            try
            {
                if (btnSearch.Enabled)
                {
                    btnSearch_Click(null, null);
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }

        }
        private void btnSearch_Click(object sender, EventArgs e)
        {
            try
            {
                if (!ValidWarehouseFilter()) return;
                FillDataToGrid();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void btnRefresh_Click(object sender, EventArgs e)
        {
            try
            {
                SetDefaultValueControl();
                FillDataToGrid();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void gridView_CustomUnboundColumnData(object sender, DevExpress.XtraGrid.Views.Base.CustomColumnDataEventArgs e)
        {
            try
            {
                if (e.IsGetData && e.Column.UnboundType != UnboundColumnType.Bound)
                {
                    EMR.EFMODEL.DataModels.V_EMR_DOCUMENT data = (EMR.EFMODEL.DataModels.V_EMR_DOCUMENT)((IList)((BaseView)sender).DataSource)[e.ListSourceRowIndex];
                    if (data != null)
                    {
                        DevExpress.XtraGrid.Views.Grid.GridView view = sender as DevExpress.XtraGrid.Views.Grid.GridView;

                        if (e.Column.FieldName == "STT")
                        {
                            e.Value = e.ListSourceRowIndex + 1 + startPage;
                        }
                        else if (e.Column.FieldName == "EXP_MEDI_STOCK_NAME")
                        {
                            e.Value = GetMediStockName(data.EXP_MEDI_STOCK_CODE);
                        }
                        else if (e.Column.FieldName == "IMP_MEDI_STOCK_NAME")
                        {
                            e.Value = GetMediStockName(data.IMP_MEDI_STOCK_CODE);
                        }
                        else if (e.Column.FieldName == "REQ_DEPARTMENT_NAME")
                        {
                            e.Value = GetDepartmentName(data.REQ_DEPARTMENT_CODE);
                        }
                        else if (e.Column.FieldName == "CREATE_TIME_DISPLAY")
                        {
                            e.Value = Inventec.Common.DateTime.Convert.TimeNumberToTimeString(data.CREATE_TIME ?? 0);
                        }
                        else if (e.Column.FieldName == "MODIFY_TIME_DISPLAY")
                        {
                            e.Value = Inventec.Common.DateTime.Convert.TimeNumberToTimeString(data.MODIFY_TIME ?? 0);
                        }
                        else if (e.Column.FieldName == "STORE_TIME_STR")
                        {
                            e.Value = Inventec.Common.DateTime.Convert.TimeNumberToTimeString((long)data.STORE_TIME);
                        }
                        else if (e.Column.FieldName == "DOB_STR")
                        {
                            e.Value = Inventec.Common.DateTime.Convert.TimeNumberToDateString(data.DOB ?? 0);
                        }
                        else if (e.Column.FieldName == "NEXT_SIGNER_STR")
                        {
                            e.Value = String.IsNullOrWhiteSpace(data.REJECTER) ? data.NEXT_SIGNER : "";
                        }
                        else if (e.Column.FieldName == "REJECT_REASON")
                        {
                            e.Value = data.REJECT_REASON;
                        }

                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        public static int? ToNullableInt(string s)
        {
            int i;
            if (int.TryParse(s, out i)) return i;
            return null;
        }

        public bool HasSpecialChars(string stString)
        {
            if (stString.Trim().StartsWith("#@!@#"))
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        private void gridView_CustomRowCellEdit(object sender, DevExpress.XtraGrid.Views.Grid.CustomRowCellEditEventArgs e)
        {
            try
            {
                DevExpress.XtraGrid.Views.Grid.GridView View = sender as DevExpress.XtraGrid.Views.Grid.GridView;
                if (e.RowHandle >= 0)
                {
                    V_EMR_DOCUMENT data = (V_EMR_DOCUMENT)gridView1.GetRow(e.RowHandle);
                    int? isConfirm = ToNullableInt((gridView1.GetRowCellValue(e.RowHandle, "IS_CONFIRM") ?? "").ToString());
                    int? isActive = ToNullableInt((gridView1.GetRowCellValue(e.RowHandle, "IS_ACTIVE") ?? "").ToString());
                    string nextSigner = (gridView1.GetRowCellValue(e.RowHandle, "NEXT_SIGNER") ?? "").ToString();
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }
        #endregion

        #region Public method

        public void FocusDispenseCode()
        {
            try
            {

            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }
        #endregion

        private void gridLookUpEdit1_EditValueChanged(object sender, EventArgs e)
        {

        }

        private void FrmEmrDocumentListAll_Load(object sender, EventArgs e)
        {
            try
            {
                //Gan ngon ngu
                LoadKeysFromlanguage();

                InitComboSTT(LoadDataToComboStatus());
                InitStatusChkOtherDocuments();
                //Nap cau hinh EMR_CONFIG cua man (so ngay loc mac dinh) truoc khi gan gia tri mac dinh
                EMR.Desktop.Plugins.EmrDocumentListAll.Config.ConfigKey.GetConfigKey();
                //Gan gia tri mac dinh
                SetDefaultValueControl();

                InitCheck(cboDocumentType, SelectionGrid__Status);

                InitCombo(cboDocumentType, GetDocumentType(), "DOCUMENT_TYPE_NAME", "ID");

                InitCheck(cboDepartment, SelectionGrid__Department);

                InitCombo(cboDepartment, GetDepartment(), "DEPARTMENT_NAME", "ID");

                //nhom "Phieu kho" - InitCheck PHAI truoc InitCombo
                InitWarehouseFilter();

                InitControlState();

                InitPopupMenu();

                //Load du lieu
                FillDataToGrid();

                txtKeyWord.Focus();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }
        //qtcode
        private void InitStatusChkOtherDocuments()
        {
            try
            {
                if(this.roomTypeId == 5 || this.roomTypeId == 6) // 5: tủ bệnh án, 6: phòng thu ngân
                {
                    chkOtherDocuments.Enabled = true; 
                }
                else
                {
                    chkOtherDocuments.Enabled = false; 
                }

                if(this.roomTypeId == 2) // 2: kho
                {
                    chkOtherDocuments.Checked = true; 
                }
            }
            catch(Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex); 
            } 
            
        }

        #region Nhom loc "Phieu kho"

        /// <summary>
        /// Chi co nghia khi man mo tu KHO. Mo tu phong khac -> an han nhom loc + 2 cot ma phieu.
        /// Dung roomTypeId == 2 theo dung quy uoc da co trong InitStatusChkOtherDocuments().
        /// </summary>
        private bool IsOpenFromMediStock()
        {
            return this.roomTypeId == ROOM_TYPE_ID__MEDI_STOCK;
        }

        private void InitWarehouseFilter()
        {
            try
            {
                if (!IsOpenFromMediStock())
                {
                    //An han (khong phai disable) ca nhom loc va 4 cot phieu kho
                    navBarGroupWarehouse.Visible = false;
                    GcExpMestCode.Visible = false;
                    GcImpMestCode.Visible = false;
                    GcExpMediStockName.Visible = false;
                    GcImpMediStockName.Visible = false;
                    GcReqDepartmentName.Visible = false;
                    return;
                }

                InitCheck(cboExpMediStock, SelectionGrid__ExpMediStock);
                InitCombo(cboExpMediStock, GetMediStocks(), "MEDI_STOCK_NAME", "ID");
                EnableComboSearch(cboExpMediStock);

                InitCheck(cboImpMediStock, SelectionGrid__ImpMediStock);
                InitCombo(cboImpMediStock, GetMediStocks(), "MEDI_STOCK_NAME", "ID");
                EnableComboSearch(cboImpMediStock);

                allDepartments = GetDepartment();
                InitCheck(cboReqDepartment, SelectionGrid__ReqDepartment);
                InitCombo(cboReqDepartment, allDepartments, "DEPARTMENT_NAME", "ID");
                EnableComboSearch(cboReqDepartment);

                //InitCheck goi ClearSelection -> ban 3 su kien SelectionChanged luc khoi tao.
                //Tat co di, khong thi lan mo dropdown dau tien se tu tim mot cach vo co.
                warehouseComboDirty = false;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        /// <summary>
        /// Cho GO DE TIM ngay trong dropdown: bat dong loc (AutoFilterRow) o dau luoi,
        /// go den dau loc den do roi tich.
        ///
        /// Khong cho go thang vao o combo, vi day la combo CHON NHIEU - chu tren o la
        /// danh sach cac muc da tich do CustomDisplayText sinh ra, go vao se de len no.
        /// </summary>
        private void EnableComboSearch(GridLookUpEdit cbo)
        {
            try
            {
                var view = cbo.Properties.View;

                cbo.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
                if (cbo.Properties.PopupFormWidth < 260) cbo.Properties.PopupFormWidth = 260;

                view.OptionsView.ShowAutoFilterRow = true;
                view.OptionsView.ShowFilterPanelMode = DevExpress.XtraGrid.Views.Base.ShowFilterPanelMode.Never;
                view.OptionsBehavior.AllowIncrementalSearch = true;

                foreach (DevExpress.XtraGrid.Columns.GridColumn col in view.Columns)
                {
                    //Cot tick do GridCheckMarksSelection tu them (FieldName "CheckMarkSelection",
                    //kieu Boolean, ColumnEdit la CheckEdit) va no KHONG tat AllowAutoFilter
                    //-> dong loc se ve ra mot o CHECKBOX gay roi. Tat han o loc cua cot nay.
                    if (col.FieldName == "CheckMarkSelection")
                    {
                        col.OptionsFilter.AllowAutoFilter = false;
                        continue;
                    }
                    //Mac dinh cua DevExpress la BeginsWith -> go "noi" KHONG ra "kho noi tru".
                    col.OptionsFilter.AutoFilterCondition =
                        DevExpress.XtraGrid.Columns.AutoFilterCondition.Contains;
                    col.OptionsFilter.ImmediateUpdateAutoFilter = true;
                }

                //To sang phan khop, dung khuon cua HisExecuteRoom / DrugUsageAnalysis
                view.ColumnFilterChanged += View_ColumnFilterChanged_Highlight;

                //Bao cho nguoi dung biet dong nay go duoc
                view.CustomDrawCell += View_CustomDrawCell_ShowPlaceholder;

                //Dong dropdown: xoa filter (khong de lan sang lan mo sau) va TU TIM neu
                //lua chon vua doi. Goi qua BeginInvoke de doi popup dong han roi moi
                //nap luoi, tranh chay long vao giua qua trinh dong editor.
                cbo.Properties.Closed += (s, e) =>
                {
                    try
                    {
                        var v = cbo.Properties.View;
                        if (v != null)
                        {
                            v.ClearColumnsFilter();
                            v.ApplyFindFilter(String.Empty);
                        }
                        if (warehouseComboDirty)
                        {
                            warehouseComboDirty = false;
                            this.BeginInvoke(new Action(() =>
                            {
                                try { this.BtnSearch(); }
                                catch (Exception ex2) { Inventec.Common.Logging.LogSystem.Warn(ex2); }
                            }));
                        }
                    }
                    catch (Exception ex) { Inventec.Common.Logging.LogSystem.Warn(ex); }
                };

                view.BestFitColumns();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        /// <summary>
        /// Ve chu mo "Go de tim ..." tren dong loc khi con trong, de nguoi dung biet
        /// cho nay go duoc. Khuon lay tu HisExecuteRoom.
        /// </summary>
        private void View_CustomDrawCell_ShowPlaceholder(object sender,
            DevExpress.XtraGrid.Views.Base.RowCellCustomDrawEventArgs e)
        {
            try
            {
                var view = sender as DevExpress.XtraGrid.Views.Grid.GridView;
                if (view == null) return;
                if (e.RowHandle != DevExpress.XtraGrid.GridControl.AutoFilterRowHandle) return;
                if (e.Column != null && e.Column.FieldName == "CheckMarkSelection") return;

                var filterValue = view.GetRowCellValue(e.RowHandle, e.Column);
                if (filterValue == null || String.IsNullOrEmpty(filterValue.ToString()))
                {
                    e.DisplayText = "Gõ để tìm ...";
                    e.Appearance.ForeColor = System.Drawing.Color.Gray;
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        /// <summary>To sang cac dong khop voi tu khoa dang go tren dong loc.</summary>
        private void View_ColumnFilterChanged_Highlight(object sender, EventArgs e)
        {
            try
            {
                var view = sender as DevExpress.XtraGrid.Views.Grid.GridView;
                if (view == null) return;

                string filterText = null;
                foreach (DevExpress.XtraGrid.Columns.GridColumn column in view.Columns)
                {
                    if (column == null || column.FilterInfo == null) continue;
                    string v = column.FilterInfo.Value as string;
                    if (!String.IsNullOrEmpty(v)) { filterText = v; break; }
                }
                view.ApplyFindFilter(String.IsNullOrEmpty(filterText) ? String.Empty : "\"" + filterText + "\"");
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        /// <summary>
        /// Doi ma kho -> ten kho de hien tren luoi. DB chi luu MA (snapshot luc ky),
        /// ten tra tu danh muc da cache o may tram. Khong tra duoc thi tra ve chinh ma
        /// (kho da bi xoa/doi ma) - van hon la de trong.
        /// </summary>
        private string GetMediStockName(string mediStockCode)
        {
            try
            {
                if (String.IsNullOrWhiteSpace(mediStockCode)) return null;
                var stock = BackendDataWorker.Get<V_HIS_MEDI_STOCK>()
                    .FirstOrDefault(o => o.MEDI_STOCK_CODE == mediStockCode);
                return stock == null ? mediStockCode : stock.MEDI_STOCK_NAME;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
                return mediStockCode;
            }
        }

        /// <summary>
        /// Doi ma khoa -> ten khoa de hien tren luoi. Dung lai danh muc da nap cho combo
        /// (allDepartments) nen khong goi them API. Tra khong ra thi tra ve chinh ma.
        /// </summary>
        private string GetDepartmentName(string departmentCode)
        {
            try
            {
                if (String.IsNullOrWhiteSpace(departmentCode)) return null;

                //Uu tien danh muc cache o may tram (giong cot kho, va co ca khoa da ngung
                //hoat dong - van bản cu van tra ra duoc ten).
                var dep = BackendDataWorker.Get<HIS_DEPARTMENT>()
                    .FirstOrDefault(o => o.DEPARTMENT_CODE == departmentCode);
                if (dep != null) return dep.DEPARTMENT_NAME;

                //Du phong: danh sach da nap cho combo (chi chua khoa IS_ACTIVE = 1)
                if (allDepartments != null)
                {
                    var dep2 = allDepartments.FirstOrDefault(o => o.DEPARTMENT_CODE == departmentCode);
                    if (dep2 != null) return dep2.DEPARTMENT_NAME;
                }
                return departmentCode;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
                return departmentCode;
            }
        }

        /// <summary>Danh muc kho lay tu cache o may tram, khong goi API</summary>
        private List<V_HIS_MEDI_STOCK> GetMediStocks()
        {
            List<V_HIS_MEDI_STOCK> result = new List<V_HIS_MEDI_STOCK>();
            try
            {
                result = BackendDataWorker.Get<V_HIS_MEDI_STOCK>()
                    .Where(o => o.IS_ACTIVE == 1)
                    .OrderBy(o => o.MEDI_STOCK_NAME)
                    .ToList();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            return result;
        }

        private void SelectionGrid__ExpMediStock(object sender, EventArgs e)
        {
            try
            {
                expMediStockSelecteds = new List<V_HIS_MEDI_STOCK>();
                warehouseComboDirty = true;
                foreach (V_HIS_MEDI_STOCK rv in (sender as GridCheckMarksSelection).Selection)
                {
                    if (rv != null)
                        expMediStockSelecteds.Add(rv);
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void SelectionGrid__ImpMediStock(object sender, EventArgs e)
        {
            try
            {
                impMediStockSelecteds = new List<V_HIS_MEDI_STOCK>();
                warehouseComboDirty = true;
                foreach (V_HIS_MEDI_STOCK rv in (sender as GridCheckMarksSelection).Selection)
                {
                    if (rv != null)
                        impMediStockSelecteds.Add(rv);
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void SelectionGrid__ReqDepartment(object sender, EventArgs e)
        {
            try
            {
                reqDepartmentSelecteds = new List<HIS_DEPARTMENT>();
                warehouseComboDirty = true;
                foreach (HIS_DEPARTMENT rv in (sender as GridCheckMarksSelection).Selection)
                {
                    if (rv != null)
                        reqDepartmentSelecteds.Add(rv);
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void cboExpMediStock_CustomDisplayText(object sender, DevExpress.XtraEditors.Controls.CustomDisplayTextEventArgs e)
        {
            e.DisplayText = BuildSelectedText(this.expMediStockSelecteds == null
                ? null : this.expMediStockSelecteds.Select(o => o.MEDI_STOCK_NAME));
        }

        private void cboImpMediStock_CustomDisplayText(object sender, DevExpress.XtraEditors.Controls.CustomDisplayTextEventArgs e)
        {
            e.DisplayText = BuildSelectedText(this.impMediStockSelecteds == null
                ? null : this.impMediStockSelecteds.Select(o => o.MEDI_STOCK_NAME));
        }

        private void cboReqDepartment_CustomDisplayText(object sender, DevExpress.XtraEditors.Controls.CustomDisplayTextEventArgs e)
        {
            e.DisplayText = BuildSelectedText(this.reqDepartmentSelecteds == null
                ? null : this.reqDepartmentSelecteds.Select(o => o.DEPARTMENT_NAME));
        }

        private string BuildSelectedText(IEnumerable<string> names)
        {
            string result = "";
            try
            {
                if (names == null) return result;
                foreach (var name in names)
                {
                    result += name + ", ";
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
            return result;
        }

        //Nut Delete tren combo = xoa nhanh lua chon
        private void cboExpMediStock_ButtonClick(object sender, DevExpress.XtraEditors.Controls.ButtonPressedEventArgs e)
        {
            ClearComboSelection(cboExpMediStock, e, ref expMediStockSelecteds);
        }

        private void cboImpMediStock_ButtonClick(object sender, DevExpress.XtraEditors.Controls.ButtonPressedEventArgs e)
        {
            ClearComboSelection(cboImpMediStock, e, ref impMediStockSelecteds);
        }

        private void cboReqDepartment_ButtonClick(object sender, DevExpress.XtraEditors.Controls.ButtonPressedEventArgs e)
        {
            ClearComboSelection(cboReqDepartment, e, ref reqDepartmentSelecteds);
        }

        private void ClearComboSelection<T>(GridLookUpEdit cbo,
            DevExpress.XtraEditors.Controls.ButtonPressedEventArgs e, ref List<T> selecteds)
        {
            try
            {
                if (e.Button.Kind != DevExpress.XtraEditors.Controls.ButtonPredefines.Delete) return;

                //Dang trong thi bam X khong doi gi -> khong nap lai luoi cho phi
                bool hadSelection = (selecteds != null && selecteds.Count > 0);

                selecteds = null;
                ResetWarehouseCombo(cbo);

                //ResetWarehouseCombo ban SelectionChanged nen co bi bat len; tat di roi
                //tu tim o day, khong thi lan dong dropdown sau se tim lai lan nua.
                warehouseComboDirty = false;

                if (hadSelection)
                {
                    this.BeginInvoke(new Action(() =>
                    {
                        try { this.BtnSearch(); }
                        catch (Exception ex2) { Inventec.Common.Logging.LogSystem.Warn(ex2); }
                    }));
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        /// <summary>
        /// Bo tich het va XOA TRANG O NGAY, khong phai doi click ra ngoai.
        /// CustomDisplayText chi chay lai khi editor co EditValueChanged, ma EditValue dang
        /// null nen set null lan nua khong sinh su kien -> phai doi gia tri that su
        /// (null -> 0, 0 la quy uoc "rong" cua SetDefaultValueControl trong form nay).
        /// </summary>
        private void ResetWarehouseCombo(GridLookUpEdit cbo)
        {
            try
            {
                GridCheckMarksSelection gridCheckMark = cbo.Properties.Tag as GridCheckMarksSelection;
                if (gridCheckMark != null)
                {
                    gridCheckMark.ClearSelection(cbo.Properties.View);
                }
                cbo.EditValue = null;
                cbo.EditValue = 0;
                cbo.Refresh();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        //2 o ma phieu: chi cho nhap so, giong khuon txtTreatmentCode
        private void txtExpMestCode_KeyPress(object sender, KeyPressEventArgs e)
        {
            try
            {
                if (!Char.IsDigit(e.KeyChar) && !Char.IsControl(e.KeyChar))
                    e.Handled = true;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void txtExpMestCode_PreviewKeyDown(object sender, PreviewKeyDownEventArgs e)
        {
            try
            {
                //Di qua BtnSearch de dung chung duong voi nut Tim va Ctrl+F (co ValidWarehouseFilter)
                if (e.KeyCode == Keys.Enter)
                {
                    this.BtnSearch();
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void txtImpMestCode_KeyPress(object sender, KeyPressEventArgs e)
        {
            try
            {
                if (!Char.IsDigit(e.KeyChar) && !Char.IsControl(e.KeyChar))
                    e.Handled = true;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void txtImpMestCode_PreviewKeyDown(object sender, PreviewKeyDownEventArgs e)
        {
            try
            {
                if (e.KeyCode == Keys.Enter)
                {
                    this.BtnSearch();
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        /// <summary>
        /// Tu dem 0 cho du 12 ky tu, giong o Ma dieu tri. Ton trong co chkNotAutoCompleteZero.
        /// </summary>
        private string NormalizeMestCode(DevExpress.XtraEditors.TextEdit txt)
        {
            string code = txt.Text.Trim();
            try
            {
                if (code.Length < 12 && !notAutoCompleteZero && checkDigit(code))
                {
                    code = string.Format("{0:000000000000}", Convert.ToInt64(code));
                    txt.Text = code;
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
            return code;
        }

        /// <summary>
        /// Ba bo loc kho/khoa khong co khoang ngay se quet toan bang -> chan.
        /// Da nhap ma phieu thi cho tim (so sanh bang tren cot da danh index, rat chon loc).
        /// </summary>
        private bool ValidWarehouseFilter()
        {
            try
            {
                if (!IsOpenFromMediStock()) return true;

                bool hasMestCode = !String.IsNullOrWhiteSpace(txtExpMestCode.Text)
                                || !String.IsNullOrWhiteSpace(txtImpMestCode.Text);
                if (hasMestCode) return true;

                bool hasStockOrDeptFilter =
                       (expMediStockSelecteds != null && expMediStockSelecteds.Count > 0)
                    || (impMediStockSelecteds != null && impMediStockSelecteds.Count > 0)
                    || (reqDepartmentSelecteds != null && reqDepartmentSelecteds.Count > 0);
                if (!hasStockOrDeptFilter) return true;

                bool hasDateRange = dtCreateTimeFrom.EditValue != null
                                    && dtCreateTimeFrom.DateTime != DateTime.MinValue
                                    && dtCreateTimeTo.EditValue != null
                                    && dtCreateTimeTo.DateTime != DateTime.MinValue;
                if (!hasDateRange)
                {
                    DevExpress.XtraEditors.XtraMessageBox.Show("Vui lòng chọn khoảng Ngày tạo.",
                        "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    dtCreateTimeFrom.Focus();
                    return false;
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            return true;
        }

        #endregion

        private void InitCombo(GridLookUpEdit cbo, object data, string DisplayValue, string ValueMember)
        {
            try
            {
                cbo.Properties.DataSource = data;
                cbo.Properties.DisplayMember = DisplayValue;
                cbo.Properties.ValueMember = ValueMember;

                DevExpress.XtraGrid.Columns.GridColumn col2 = cbo.Properties.View.Columns.AddField(DisplayValue);
                col2.VisibleIndex = 1;
                col2.Width = 200;
                col2.Caption = "Tất cả";
                cbo.Properties.PopupFormWidth = 200;
                cbo.Properties.View.OptionsView.ShowColumnHeaders = true;
                cbo.Properties.View.OptionsSelection.MultiSelect = true;

                GridCheckMarksSelection gridCheckMark = cbo.Properties.Tag as GridCheckMarksSelection;
                if (gridCheckMark != null)
                {
                    //gridCheckMark.SelectAll(cbo.Properties.DataSource);
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void InitCheck(GridLookUpEdit cbo, GridCheckMarksSelection.SelectionChangedEventHandler eventSelect)
        {
            try
            {
                GridCheckMarksSelection gridCheck = new GridCheckMarksSelection(cbo.Properties);
                gridCheck.SelectionChanged += new GridCheckMarksSelection.SelectionChangedEventHandler(eventSelect);
                cbo.Properties.Tag = gridCheck;
                cbo.Properties.View.OptionsSelection.MultiSelect = true;
                GridCheckMarksSelection gridCheckMark = cbo.Properties.Tag as GridCheckMarksSelection;
                if (gridCheckMark != null)
                {
                    gridCheckMark.ClearSelection(cbo.Properties.View);
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void SelectionGrid__Status(object sender, EventArgs e)
        {
            try
            {
                documentTypeSelecteds = new List<EMR.EFMODEL.DataModels.EMR_DOCUMENT_TYPE>();
                foreach (EMR.EFMODEL.DataModels.EMR_DOCUMENT_TYPE rv in (sender as GridCheckMarksSelection).Selection)
                {
                    if (rv != null)
                        documentTypeSelecteds.Add(rv);
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void SelectionGrid__Department(object sender, EventArgs e)
        {
            try
            {
                departmentSelecteds = new List<HIS_DEPARTMENT>();
                foreach (HIS_DEPARTMENT rv in (sender as GridCheckMarksSelection).Selection)
                {
                    if (rv != null)
                        departmentSelecteds.Add(rv);
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void cboDocumentType_CustomDisplayText(object sender, DevExpress.XtraEditors.Controls.CustomDisplayTextEventArgs e)
        {
            try
            {
                e.DisplayText = "";
                string dayName = "";
                if (this.documentTypeSelecteds != null && this.documentTypeSelecteds.Count > 0)
                {
                    foreach (var item in this.documentTypeSelecteds)
                    {
                        dayName += item.DOCUMENT_TYPE_NAME + ", ";
                    }
                }

                e.DisplayText = dayName;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void gridView1_RowCellStyle(object sender, DevExpress.XtraGrid.Views.Grid.RowCellStyleEventArgs e)
        {
            try
            {
                if (e.RowHandle >= 0)
                {
                    var data = (V_EMR_DOCUMENT)((IList)((BaseView)sender).DataSource)[e.RowHandle];
                    if (data != null)
                    {
                        if (data.IS_DELETE == 1)// đã xóa
                        {
                            e.Appearance.ForeColor = Color.Red;
                            e.Appearance.Font = new System.Drawing.Font(e.Appearance.Font, System.Drawing.FontStyle.Strikeout);
                        }
                        else if (data.COUNT_RESIGN_FAILED != null && data.COUNT_RESIGN_FAILED > 0)
                        {
                            e.Appearance.ForeColor = Color.Maroon;
                        }
                        else if (!String.IsNullOrEmpty(data.REJECTER))// bị từ chối
                        {
                            e.Appearance.ForeColor = Color.Red;
                        }

                        else if (data.COUNT_RESIGN_WAIT != null && data.COUNT_RESIGN_WAIT > 0)
                        {
                            e.Appearance.ForeColor = Color.Green;
                        }
                        else if (!String.IsNullOrWhiteSpace(data.NEXT_SIGNER))
                        {
                            e.Appearance.ForeColor = Color.Blue;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void txtTreatmentCode_KeyPress(object sender, KeyPressEventArgs e)
        {
            try
            {
                if (!Char.IsDigit(e.KeyChar) && !Char.IsControl(e.KeyChar))
                    e.Handled = true;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void txtTreatmentCode_PreviewKeyDown(object sender, PreviewKeyDownEventArgs e)
        {
            try
            {
                if (e.KeyCode == Keys.Enter)
                {
                    if (!String.IsNullOrWhiteSpace(txtTreatmentCode.Text))
                    {
                        this.FillDataToGrid();
                    } 
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void txtPatientCode_KeyPress(object sender, KeyPressEventArgs e)
        {
            try
            {
                if (!Char.IsDigit(e.KeyChar) && !Char.IsControl(e.KeyChar))
                    e.Handled = true;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void txtPatientCode_PreviewKeyDown(object sender, PreviewKeyDownEventArgs e)
        {
            try
            {
                if (e.KeyCode == Keys.Enter)
                {
                    if (!String.IsNullOrWhiteSpace(txtPatientCode.Text))
                    {
                        this.FillDataToGrid();
                    } 
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }
        private void SetDefaultValueControl()
        {
            try
            {
                txtKeyWord.Text = "";
                txtTreatmentCode.Text = "";
                txtPatientCode.Text = "";
                cboStatus.EditValue = 0;
                cboDocumentType.EditValue = 0;
                cboDepartment.EditValue = 0;
                //reset nhom "Phieu kho" khi bam Lam lai
                txtExpMestCode.Text = "";
                txtImpMestCode.Text = "";
                expMediStockSelecteds = null;
                impMediStockSelecteds = null;
                reqDepartmentSelecteds = null;
                ResetWarehouseCombo(cboExpMediStock);
                ResetWarehouseCombo(cboImpMediStock);
                ResetWarehouseCombo(cboReqDepartment);
                //ResetWarehouseCombo cung ban SelectionChanged; nut Lam lai da tu tim roi
                //nen tat co, tranh tim 2 lan.
                warehouseComboDirty = false;
                //Khoang ngay tao mac dinh: EMR_CONFIG "EMR.EMR_DOCUMENT.LIST_ALL.DAY_NUMBER" > 0 -> tu hom nay lui n ngay den hom nay
                //(vien du lieu lon nen dat 7); khong cau hinh -> dau thang den cuoi thang nhu truoc.
                DateTime now = DateTime.Now;
                DateTime startDate;
                DateTime endDate;
                if (EMR.Desktop.Plugins.EmrDocumentListAll.Config.ConfigKey.ListAllDayNumber > 0)
                {
                    startDate = now.Date.AddDays(-EMR.Desktop.Plugins.EmrDocumentListAll.Config.ConfigKey.ListAllDayNumber);
                    endDate = now.Date;
                }
                else
                {
                    startDate = new DateTime(now.Year, now.Month, 1);
                    endDate = startDate.AddMonths(1).AddDays(-1);
                }

                dtCreateTimeFrom.DateTime = startDate;
                dtCreateTimeTo.DateTime = endDate;
                Inventec.Common.Logging.LogSystem.Info("EmrDocumentListAll.SetDefaultValueControl: DAY_NUMBER=" + EMR.Desktop.Plugins.EmrDocumentListAll.Config.ConfigKey.ListAllDayNumber
                    + ", range=" + startDate.ToString("yyyyMMdd") + "-" + endDate.ToString("yyyyMMdd") + ", roomTypeId=" + this.roomTypeId + ", chkOtherDocuments=" + chkOtherDocuments.Checked + "/enabled=" + chkOtherDocuments.Enabled);

                txtKeyWord.Focus();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private bool checkDigit(string s)
        {
            bool result = false;
            try
            {
                for (int i = 0; i < s.Length; i++)
                {
                    if (char.IsDigit(s[i]) == true) result = true;
                    else result = false;
                }
                return result;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
                return result;
            }
        }

        private void InitControlState()
        {

            try
            {
                this.currentControlStateRDO = controlStateWorker.GetData(moduleLink);
                if (this.currentControlStateRDO != null && this.currentControlStateRDO.Count > 0)
                {
                    foreach (var item in this.currentControlStateRDO)
                    {
                        if (item.KEY == chkNotAutoCompleteZero.Name)
                        {
                            chkNotAutoCompleteZero.Checked = item.VALUE == "1";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }

        }
        private void chkNotAutoCompleteZero_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                this.notAutoCompleteZero = chkNotAutoCompleteZero.Checked;
                WaitingManager.Show();
                HIS.Desktop.Library.CacheClient.ControlStateRDO csAddOrUpdate = (this.currentControlStateRDO != null && this.currentControlStateRDO.Count > 0) ? this.currentControlStateRDO.FirstOrDefault(o => o.KEY == chkNotAutoCompleteZero.Name && o.MODULE_LINK == moduleLink) : null;
                if (csAddOrUpdate != null)
                {
                    csAddOrUpdate.VALUE = (chkNotAutoCompleteZero.Checked ? "1" : "");
                }
                else
                {
                    csAddOrUpdate = new HIS.Desktop.Library.CacheClient.ControlStateRDO();
                    csAddOrUpdate.KEY = chkNotAutoCompleteZero.Name;
                    csAddOrUpdate.VALUE = (chkNotAutoCompleteZero.Checked ? "1" : "");
                    csAddOrUpdate.MODULE_LINK = moduleLink;
                    if (this.currentControlStateRDO == null)
                        this.currentControlStateRDO = new List<HIS.Desktop.Library.CacheClient.ControlStateRDO>();
                    this.currentControlStateRDO.Add(csAddOrUpdate);
                }
                this.controlStateWorker.SetData(this.currentControlStateRDO);
                WaitingManager.Hide();
            }
            catch (Exception ex)
            {
                WaitingManager.Hide();
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void gridView1_CustomRowCellEdit(object sender, DevExpress.XtraGrid.Views.Grid.CustomRowCellEditEventArgs e)
        {

        }

        private void InitPopupMenu()
        {
            try
            {
                popupMenuGrid = new ContextMenuStrip();
                var menuItemDownload = new ToolStripMenuItem("Tải văn bản");
                menuItemDownload.Click += MenuItemDownload_Click;
                popupMenuGrid.Items.Add(menuItemDownload);

                gridView1.MouseUp += gridView1_MouseUp;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void gridView1_MouseUp(object sender, MouseEventArgs e)
        {
            try
            {
                if (e.Button == MouseButtons.Right)
                {
                    DevExpress.XtraGrid.Views.Grid.GridView view = sender as DevExpress.XtraGrid.Views.Grid.GridView;
                    GridHitInfo hi = view.CalcHitInfo(e.Location);
                    if (hi.InRowCell || hi.InRow)
                    {
                        var row = (V_EMR_DOCUMENT)view.GetRow(hi.RowHandle);
                        if (row != null)
                        {
                            rightClickRowData = row;
                            popupMenuGrid.Show(gridControl1, e.Location);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void MenuItemDownload_Click(object sender, EventArgs e)
        {
            try
            {
                if (rightClickRowData == null) return;

                CommonParam param = new CommonParam();
                var apiResult = GetEmrDocumentFile(rightClickRowData.ID, false, null, false, ref param);
                if (apiResult != null && apiResult.Count > 0)
                {
                    SaveFileDialog saveFileDialog = new SaveFileDialog();
                    string defaultFileName = !String.IsNullOrWhiteSpace(rightClickRowData.DOCUMENT_CODE)
                        ? rightClickRowData.DOCUMENT_CODE
                        : "EmrDocument";
                    saveFileDialog.FileName = defaultFileName + ".pdf";
                    saveFileDialog.Filter = "PDF files (*.pdf)|*.pdf";
                    saveFileDialog.Title = "Tải văn bản";

                    if (saveFileDialog.ShowDialog() == DialogResult.OK)
                    {
                        var temFile = System.IO.Path.Combine(Application.StartupPath + "\\temp\\");
                        if (!Directory.Exists(temFile)) Directory.CreateDirectory(temFile);

                        temFile = System.IO.Path.Combine(temFile, string.Format("{0}.pdf", Guid.NewGuid()));
                        List<string> joinStreams = new List<string>();

                        foreach (var item in apiResult)
                        {
                            if (item.Extension.ToLower().Equals("pdf"))
                            {
                                string pdfAddFile = Utils.GenerateTempFileWithin();
                                Utils.ByteToFile(Utils.StreamToByte(new MemoryStream(Convert.FromBase64String(item.Base64Data))), pdfAddFile);
                                joinStreams.Add(pdfAddFile);
                            }
                        }

                        if (joinStreams.Count == 1)
                        {
                            // Chi co 1 file PDF: giu nguyen file goc tu EMR. Ghep qua PdfConcatenate se sinh file moi,
                            // chu ky so trong file (ByteRange) khong con khop => khong xac thuc duoc.
                            File.Copy(joinStreams[0], temFile, true);
                        }
                        else
                        {
                            Stream currentStream = File.Open(temFile, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite);
                            var pdfConcat = new iTextSharp.text.pdf.PdfConcatenate(currentStream);
                            var pages = new List<int>();

                            foreach (var file in joinStreams)
                            {
                                iTextSharp.text.pdf.PdfReader pdfReader = null;
                                pdfReader = new iTextSharp.text.pdf.PdfReader(file);
                                pages = new List<int>();
                                for (int i = 0; i <= pdfReader.NumberOfPages; i++)
                                {
                                    pages.Add(i);
                                }
                                pdfReader.SelectPages(pages);
                                pdfConcat.AddPages(pdfReader);
                                pdfReader.Close();
                            }
                            try
                            {
                                pdfConcat.Close();
                            }
                            catch { }
                        }

                        foreach (var file in joinStreams)
                        {
                            try
                            {
                                File.Delete(file);
                            }
                            catch { }
                        }

                        if (File.Exists(temFile))
                        {
                            File.Copy(temFile, saveFileDialog.FileName, true);
                            File.Delete(temFile);
                            XtraMessageBox.Show("Tải văn bản thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        else
                        {
                            XtraMessageBox.Show("Không tìm thấy được văn bản!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }
                }
                else
                {
                    MessageManager.Show(this.ParentForm, param, false);
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
                XtraMessageBox.Show("Có lỗi xảy ra khi tải văn bản!", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error); 
            }
        }

        private void cboDepartment_CustomDisplayText(object sender, DevExpress.XtraEditors.Controls.CustomDisplayTextEventArgs e)
        {
            try
            {
                e.DisplayText = "";
                string dayName = "";
                if (this.departmentSelecteds != null && this.departmentSelecteds.Count > 0)
                {
                    foreach (var item in this.departmentSelecteds)
                    {
                        dayName += item.DEPARTMENT_NAME + ", ";
                    }
                    e.DisplayText = dayName;
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }
        private List<EmrDocumentFileSDO> GetEmrDocumentFile(long documentId, bool? IsMerge, bool? IsShowPatientSign, bool? IsShowWatermark, ref CommonParam paramCommon)
        {
            EmrDocumentDownloadFileSDO sdo = new EmrDocumentDownloadFileSDO();
            var emrFilter = new EMR.Filter.EmrDocumentViewFilter();
            emrFilter.ID = documentId;
            sdo.EmrDocumentViewFilter = emrFilter;
            sdo.EmrDocumentViewFilter.IS_OUTSIDE_TREATMENT = chkOtherDocuments.Checked ? true : false; 
            sdo.IsMerge = IsMerge;
            sdo.IsShowPatientSign = IsShowPatientSign;
            sdo.IsShowWatermark = IsShowWatermark;
            sdo.IsView = null;
            var room = BackendDataWorker.Get<V_HIS_ROOM>().FirstOrDefault(o => o.ID == this.moduleData.RoomId);
            sdo.RoomCode = room != null ? room.ROOM_CODE : null;
            sdo.DepartmentCode = room != null ? room.DEPARTMENT_CODE : null;
            return new BackendAdapter(paramCommon).Post<List<EmrDocumentFileSDO>>("api/EmrDocument/DownloadFile", ApiConsumers.EmrConsumer, sdo, paramCommon);
        }
        private void repositoryItemButtonEdit1_Click(object sender, EventArgs e)
        {
        }

        private void gridView1_MouseDown(object sender, MouseEventArgs e)
        {
            try
            {
                DevExpress.XtraGrid.Views.Grid.GridView view = sender as DevExpress.XtraGrid.Views.Grid.GridView;
                GridHitInfo hi = view.CalcHitInfo(e.Location);
                if ((Control.ModifierKeys & Keys.Control) != Keys.Control)
                {
                    if (hi.InRowCell)
                    {
                        var row = (V_EMR_DOCUMENT)gridView1.GetRow(hi.RowHandle);
                        if (row != null)
                        {
                            if (hi.Column.FieldName == "DETAIL")
                            {
                                #region ----- DETAIL -----
                                try
                                {
                                    CommonParam param = new CommonParam();
                                    var apiResult = GetEmrDocumentFile(row.ID, false, null, false, ref param);
                                    if (apiResult != null && apiResult.Count > 0)
                                    {
                                        //goi tool view
                                        var temFile = System.IO.Path.Combine(Application.StartupPath + "\\temp\\");
                                        if (!Directory.Exists(temFile)) Directory.CreateDirectory(temFile);

                                        temFile = System.IO.Path.Combine(temFile, string.Format("{0}.pdf", Guid.NewGuid()));
                                        List<string> joinStreams = new List<string>();

                                        List<MemoryStream> documentData = new List<MemoryStream>();
                                        foreach (var item in apiResult)
                                        {
                                            if (item.Extension.ToLower().Equals("pdf"))
                                            {
                                                string pdfAddFile = Utils.GenerateTempFileWithin();
                                                Utils.ByteToFile(Utils.StreamToByte(new MemoryStream(Convert.FromBase64String(item.Base64Data))), pdfAddFile);
                                                joinStreams.Add(pdfAddFile);
                                            }
                                        }

                                        if (joinStreams.Count == 1)
                                        {
                                            // Chi co 1 file PDF: giu nguyen file goc tu EMR. Ghep qua PdfConcatenate se sinh file moi,
                                            // chu ky so trong file (ByteRange) khong con khop => khong xac thuc duoc.
                                            File.Copy(joinStreams[0], temFile, true);
                                        }
                                        else
                                        {
                                            Stream currentStream = File.Open(temFile, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite);

                                            var pdfConcat = new iTextSharp.text.pdf.PdfConcatenate(currentStream);

                                            var pages = new List<int>();
                                            Inventec.Common.Logging.LogSystem.Debug(Inventec.Common.Logging.LogUtil.TraceData("Đây là dữ liệu joinStreams: " + Inventec.Common.Logging.LogUtil.GetMemberName(() => joinStreams), joinStreams));

                                            foreach (var file in joinStreams)
                                            {
                                                iTextSharp.text.pdf.PdfReader pdfReader = null;
                                                pdfReader = new iTextSharp.text.pdf.PdfReader(file);
                                                pages = new List<int>();
                                                for (int i = 0; i <= pdfReader.NumberOfPages; i++)
                                                {
                                                    pages.Add(i);
                                                }
                                                pdfReader.SelectPages(pages);
                                                pdfConcat.AddPages(pdfReader);
                                                pdfReader.Close();
                                            }
                                            try
                                            {
                                                pdfConcat.Close();
                                            }
                                            catch { }
                                        }

                                        foreach (var file in joinStreams)
                                        {
                                            try
                                            {
                                                File.Delete(file);
                                            }
                                            catch { }
                                        }

                                        SignLibraryGUIProcessor libraryProcessor = new SignLibraryGUIProcessor();
                                        Inventec.Common.SignLibrary.ADO.InputADO inputADO = new HIS.Desktop.Plugins.Library.EmrGenerate.EmrGenerateProcessor().GenerateInputADO(row.TREATMENT_CODE, row.DOCUMENT_CODE, row.DOCUMENT_NAME, moduleData.RoomId);

                                        // truyền paper
                                        if (row.WIDTH != null && row.HEIGHT != null && row.RAW_KIND != null)
                                        {
                                            inputADO.PaperSizeDefault = new System.Drawing.Printing.PaperSize(row.PAPER_NAME, (int)row.WIDTH, (int)row.HEIGHT);
                                            if (row.RAW_KIND != null)
                                            {
                                                inputADO.PaperSizeDefault.RawKind = (int)row.RAW_KIND;
                                            }
                                        }
                                        //qtcode
                                        inputADO.IsOutsideTreatment = row.IS_OUTSIDE_TREATMENT;
                                        Inventec.Common.Logging.LogSystem.Debug(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => inputADO.PaperSizeDefault), inputADO.PaperSizeDefault));

                                        if (!String.IsNullOrWhiteSpace(temFile) && File.Exists(temFile))
                                            libraryProcessor.ShowPopup(temFile, inputADO);
                                        else
                                        {
                                            XtraMessageBox.Show("Không tìm thấy được văn bản ký");
                                        }

                                        if (File.Exists(temFile)) File.Delete(temFile);
                                    }
                                    else
                                    {
                                        MessageManager.Show(this.ParentForm, param, false);
                                    }
                                }
                                catch (Exception ex)
                                {
                                    Inventec.Common.Logging.LogSystem.Error(ex);
                                }
                                #endregion
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void checkEdit1_CheckedChanged(object sender, EventArgs e)
        {

        }

        //private void InitCboDepartment()
        //{
        //    try
        //    {
        //        CommonParam param = new CommonParam();
        //        EmrDocumentViewFilter filter = new EmrDocumentViewFilter();
        //        filter.IS_ACTIVE = 1;

        //        DepartmentSelecteds = new BackendAdapter(param).Get<List<HIS_DEPARTMENT>>("api/HisDepartment/Get", ApiConsumers.MosConsumer, filter, param).ToList();
        //        List<ColumnInfo> columnInfos = new List<ColumnInfo>();
        //        columnInfos.Add(new ColumnInfo("DEPARTMENT_CODE", "Mã khoa", 100, 1));
        //        columnInfos.Add(new ColumnInfo("DEPARTMENT_NAME", "Tên khoa", 250, 2));
        //        ControlEditorADO controlEditorADO = new ControlEditorADO("DEPARTMENT_NAME", "ID", columnInfos, true, 350);
        //        ControlEditorLoader.Load(cboDepartment, DepartmentSelecteds, controlEditorADO);
        //    }
        //    catch (Exception ex)
        //    {
        //        Inventec.Common.Logging.LogSystem.Warn(ex);
        //    }
        //}
    }
}
