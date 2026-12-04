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
using AutoMapper;
using DevExpress.Data;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using DevExpress.XtraEditors.Filtering;
using DevExpress.XtraEditors.ViewInfo;
using DevExpress.XtraExport;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTreeList;
using DevExpress.XtraTreeList.Nodes;
using EMR.EFMODEL.DataModels;
using EMR.Filter;
using EMR.SDO;
using HIS.Desktop.ApiConsumer;
using HIS.Desktop.Common;
using HIS.Desktop.Controls.Session;
using HIS.Desktop.LibraryMessage;
using HIS.Desktop.LocalStorage.BackendData;
using HIS.Desktop.LocalStorage.ConfigApplication;
using HIS.Desktop.LocalStorage.ConfigSystem;
using HIS.Desktop.LocalStorage.LocalData;
using HIS.Desktop.Plugins.EmrDocument.Base;
using HIS.Desktop.Plugins.EmrDocument.Config;
using HIS.Desktop.Plugins.EmrDocument.Resources;
using HIS.Desktop.Plugins.Library.EmrGenerate;
using HIS.Desktop.Utility;
using Inventec.Common.Adapter;
using Inventec.Common.Controls.EditorLoader;
using Inventec.Common.Logging;
using Inventec.Common.SignFile;
using Inventec.Common.SignLibrary;
using Inventec.Common.SignLibrary.ADO;
using Inventec.Common.SignLibrary.DTO;
using Inventec.Common.SignLibrary.LibraryMessage;
using Inventec.Core;
using Inventec.Desktop.Common.Controls.ValidationRule;
using Inventec.Desktop.Common.LanguageManager;
using Inventec.Desktop.Common.LibraryMessage;
using Inventec.Desktop.Common.Message;
using iTextSharp.text;
using iTextSharp.text.pdf;
using MOS.EFMODEL.DataModels;
using MOS.Filter;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Resources;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static Aspose.Pdf.Operator;

namespace HIS.Desktop.Plugins.EmrDocument
{
    public partial class EmrDocumentForm : FormBase
    {
        #region Declare
        public HIS.Desktop.Library.CacheClient.ControlStateWorker controlStateWorker;
        public List<HIS.Desktop.Library.CacheClient.ControlStateRDO> currentControlStateRDO;
        int rowCount = 0;
        int dataTotal = 0;
        int startPage = 0;
        DelegateSelectData delegateSelect = null;
        Inventec.Desktop.Common.Modules.Module currentModule;
        Dictionary<string, int> dicOrderTabIndexControl = new Dictionary<string, int>();
        V_HIS_ROOM room = null;
        long _TreatmentId = 0;
        string treatmentCode = "";
        List<long> treatmentIds = new List<long>();
        List<string> treatmentCodes = new List<string>();
        List<EmrDocumentADO> listData;
        List<EmrDocumentADO> listDataTrue;
        static List<EmrDocumentADO> listDataTrueStatic;
        EmrDocumentADO curentEmrDocument;
        string PatientCode = "";
        List<EMR_TREATMENT> lstTreatment = new List<EMR_TREATMENT>();
        List<long> lstTreatmentID = new List<long>();
        List<long> lstTreatmentID_Treatment = new List<long>();
        List<NumOrderDocumentSDO> listNumOrderDocument = new List<NumOrderDocumentSDO>();
        /// <summary>
        /// lấy các dữ liệu có ID > 0
        /// </summary>
        List<EmrDocumentADO> lstDataPage;

        int currentPage = 0;

        string loginName = null;
        List<ACS.EFMODEL.DataModels.ACS_CONTROL> controlAcs;
        //vCong57965: nút phân quyền xem văn bản đã hủy
        const string CONTROL_CODE__XEM_VAN_BAN_DA_HUY = "EMR000005";
        bool isViewDeletedByControl = false;
        const string STATUS__DA_HUY = "Đã hủy";
        List<DevExpress.XtraTreeList.Columns.TreeListColumn> cancelInfoColumns;

        bool isStore = false;
        bool isInit = true;
        bool IsSigning = false;
        /// <summary>Tài khoản đang đăng nhập có trong danh sách người ký EMR (EMR_SIGNER) không; null = chưa xác định (vCong 63522).</summary>
        bool? isCurrentLoginEmrSigner = null;
        bool checkreason = false;
        bool checkColumn = false;
        List<EMR.EFMODEL.DataModels.EMR_DOCUMENT_GROUP> currentDocumentGroups;
        string outPdfFile = "";
        DocumentUpdateStateForIntegrateSystem documentUpdateStateForIntegrateSystem;
        Dictionary<long, string> DicoutPdfFile;
        string emrTreatmentStoreCode;
        RefeshReference refreshData = null;
        List<EMR_DOCUMENT_TYPE> lstEmrType { get; set; }
        List<PatientSignType> lstPatientSignType = new List<PatientSignType>();
        bool isFirstLoad = false;
        #endregion

        public EmrDocumentForm(Inventec.Desktop.Common.Modules.Module module, DelegateSelectData delegateData, RefeshReference fr)
            : base(module)
        {
            InitializeComponent();
            currentModule = module;
            this.refreshData = fr;
            this.delegateSelect = delegateData;
            try
            {
                string iconPath = System.IO.Path.Combine(HIS.Desktop.LocalStorage.Location.ApplicationStoreLocation.ApplicationStartupPath, System.Configuration.ConfigurationSettings.AppSettings["Inventec.Desktop.Icon"]);
                this.Icon = Icon.ExtractAssociatedIcon(iconPath);
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
            }
        }

        public EmrDocumentForm(Inventec.Desktop.Common.Modules.Module module, long _treatmentId, RefeshReference fr)
            : base(module)
        {
            InitializeComponent();
            this.refreshData = fr;
            currentModule = module;
            this._TreatmentId = _treatmentId;
            try
            {
                string iconPath = System.IO.Path.Combine(HIS.Desktop.LocalStorage.Location.ApplicationStoreLocation.ApplicationStartupPath, System.Configuration.ConfigurationSettings.AppSettings["Inventec.Desktop.Icon"]);
                this.Icon = Icon.ExtractAssociatedIcon(iconPath);
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
            }
        }

        public EmrDocumentForm(Inventec.Desktop.Common.Modules.Module module, string _treatmentCode, bool isSigning, RefeshReference fr)
            : base(module)
        {
            InitializeComponent();
            currentModule = module;
            this.refreshData = fr;
            this.treatmentCode = _treatmentCode;
            this.IsSigning = isSigning;
            try
            {
                string iconPath = System.IO.Path.Combine(HIS.Desktop.LocalStorage.Location.ApplicationStoreLocation.ApplicationStartupPath, System.Configuration.ConfigurationSettings.AppSettings["Inventec.Desktop.Icon"]);
                this.Icon = Icon.ExtractAssociatedIcon(iconPath);
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
            }
        }

        public EmrDocumentForm(Inventec.Desktop.Common.Modules.Module module, List<string> _treatmentCodes, bool _isStore, RefeshReference fr)
            : base(module)
        {
            InitializeComponent();
            currentModule = module;
            this.refreshData = fr;
            this.treatmentCodes = _treatmentCodes;
            this.isStore = _isStore;
            try
            {
                string iconPath = System.IO.Path.Combine(HIS.Desktop.LocalStorage.Location.ApplicationStoreLocation.ApplicationStartupPath, System.Configuration.ConfigurationSettings.AppSettings["Inventec.Desktop.Icon"]);
                this.Icon = Icon.ExtractAssociatedIcon(iconPath);
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
            }
        }

        public EmrDocumentForm(Inventec.Desktop.Common.Modules.Module module, RefeshReference fr)
            : base(module)
        {
            try
            {
                InitializeComponent();
                this.refreshData = fr;
                currentModule = module;
                try
                {
                    string iconPath = System.IO.Path.Combine(HIS.Desktop.LocalStorage.Location.ApplicationStoreLocation.ApplicationStartupPath, System.Configuration.ConfigurationSettings.AppSettings["Inventec.Desktop.Icon"]);
                    this.Icon = Icon.ExtractAssociatedIcon(iconPath);
                }
                catch (Exception ex)
                {
                    LogSystem.Warn(ex);
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        #region Loadform
        private void EmrDocumentForm_Load(object sender, EventArgs e)
        {
            try
            {
                HIS.Desktop.LocalStorage.EmrConfig.ConfigLoader.Refresh();
                Config.ConfigKey.GetConfigKey();
                this.controlAcs = new List<ACS.EFMODEL.DataModels.ACS_CONTROL>();
                GetControlAcs();
                this.documentUpdateStateForIntegrateSystem = new DocumentUpdateStateForIntegrateSystem();
                loginName = Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginName();
                if (IsSigning)
                {
                    cboStatus.Focus();
                    cboStatus.EditValue = "Đang ký";
                }
                else
                {
                    cboStatus.EditValue = "Tất cả";
                }
                if (Config.ConfigKey.deleteFileOption == "1")
                {
                    lciIncludeDelete.Visibility = DevExpress.XtraLayout.Utils.LayoutVisibility.Never;
                }
                else
                {
                    lciIncludeDelete.Visibility = DevExpress.XtraLayout.Utils.LayoutVisibility.Always;
                }
                this.InitCancelInfoColumns();
                this.InitControlState();
                this.ProcessGroupRow();
                MeShow();
                isInit = false;
                InitEmployee();
                if (refreshData != null)
                    this.refreshData();

            }
            catch (Exception ex) { Inventec.Common.Logging.LogSystem.Warn(ex); }
        }

        void GetControlAcs()
        {
            try
            {
                CommonParam param = new CommonParam();
                ACS.SDO.AcsTokenLoginSDO tokenLoginSDOForAuthorize = new ACS.SDO.AcsTokenLoginSDO();
                tokenLoginSDOForAuthorize.LOGIN_NAME = Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginName();
                tokenLoginSDOForAuthorize.APPLICATION_CODE = GlobalVariables.APPLICATION_CODE;

                var acsAuthorize = new BackendAdapter(param).Get<ACS.SDO.AcsAuthorizeSDO>(HIS.Desktop.ApiConsumer.AcsRequestUriStore.ACS_TOKEN__AUTHORIZE, HIS.Desktop.ApiConsumer.ApiConsumers.AcsConsumer, tokenLoginSDOForAuthorize, param);

                if (acsAuthorize != null)
                {
                    controlAcs = acsAuthorize.ControlInRoles.ToList();
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void EmrDocumentForm_Leave(object sender, EventArgs e)
        {
            try
            {
                this.refreshData();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private async Task InitEmployee()
        {
            try
            {
                CommonParam param = new CommonParam();
                HisEmployeeFilter filter = new HisEmployeeFilter();
                filter.LOGINNAME__EXACT = loginName;
                Inventec.Common.Logging.LogSystem.Debug(Inventec.Common.Logging.LogUtil.TraceData("filter1", filter));
                var hisEmployeedatas = new BackendAdapter(param).Get<List<HIS_EMPLOYEE>>("/api/HisEmployee/Get", ApiConsumers.MosConsumer, filter, param);
                var hisEmployeedata = (hisEmployeedatas != null && hisEmployeedatas.Count > 0) ? hisEmployeedatas.FirstOrDefault() : null;
                bool isAdmin = hisEmployeedata != null && hisEmployeedata.IS_ADMIN == 1;
                //vCong57965: có nút "Xem văn bản đã hủy" thì xử lý mới; không có nút thì giữ như cũ
                this.isViewDeletedByControl = controlAcs != null && controlAcs.FirstOrDefault(o => o.CONTROL_CODE == CONTROL_CODE__XEM_VAN_BAN_DA_HUY) != null;
                if (isAdmin || this.isViewDeletedByControl)
                {
                    checkIncludeDelete.Enabled = true;
                }
                else
                {
                    checkIncludeDelete.Enabled = false;
                }

                if (this.isViewDeletedByControl)
                {
                    if (!cboStatus.Properties.Items.Contains(STATUS__DA_HUY))
                    {
                        cboStatus.Properties.Items.Add(STATUS__DA_HUY);
                    }
                    //Mặc định tích "Bao gồm hủy" (tải lại danh sách qua sự kiện CheckedChanged)
                    if (Config.ConfigKey.IsHasConnectionEmr && lciIncludeDelete.Visibility != DevExpress.XtraLayout.Utils.LayoutVisibility.Never && !checkIncludeDelete.Checked)
                    {
                        checkIncludeDelete.Checked = true;
                    }
                }
            }
            catch (Exception ex) { Inventec.Common.Logging.LogSystem.Warn(ex); }
        }

        private void MeShow()
        {
            if (!Config.ConfigKey.IsHasConnectionEmr)
                return;
            this.lstTreatment = new List<EMR_TREATMENT>();

            if (!String.IsNullOrWhiteSpace(this.treatmentCode))
            {
                EMR.Filter.EmrTreatmentFilter filter = new EMR.Filter.EmrTreatmentFilter();
                filter.TREATMENT_CODE__EXACT = this.treatmentCode;
                var treatments = new BackendAdapter(new CommonParam()).Get<List<EMR_TREATMENT>>("api/EmrTreatment/Get", ApiConsumer.ApiConsumers.EmrConsumer, filter, null);
                if (treatments != null && treatments.Count > 0)
                {
                    this._TreatmentId = treatments.FirstOrDefault().ID;
                }
            }
            else if (treatmentCodes != null && treatmentCodes.Count > 0)
            {
                EMR.Filter.EmrTreatmentFilter filter = new EMR.Filter.EmrTreatmentFilter();
                filter.TREATMENT_CODEs = this.treatmentCodes;
                var treatments = new BackendAdapter(new CommonParam()).Get<List<EMR_TREATMENT>>("api/EmrTreatment/Get", ApiConsumer.ApiConsumers.EmrConsumer, filter, null);
                if (treatments != null && treatments.Count > 0)
                {
                    this.treatmentIds = treatments.Select(s => s.ID).ToList();
                }
            }

            Inventec.Common.Logging.LogSystem.Info("treatmentCode1: " + this.treatmentCode + " _TreatmentId: " + this._TreatmentId);
            if (this._TreatmentId != 0 && this._TreatmentId != null)
            {
                EMR.Filter.EmrTreatmentFilter filter = new EMR.Filter.EmrTreatmentFilter();
                filter.ID = this._TreatmentId;
                var Treatmentlst = new BackendAdapter(new CommonParam()).Get<List<EMR_TREATMENT>>("api/EmrTreatment/Get", ApiConsumer.ApiConsumers.EmrConsumer, filter, null);
                if (Treatmentlst != null && Treatmentlst.Count > 0)
                {
                    this.PatientCode = Treatmentlst.FirstOrDefault().PATIENT_CODE;
                    this.treatmentCode = Treatmentlst.FirstOrDefault().TREATMENT_CODE;
                    this.emrTreatmentStoreCode = Treatmentlst.FirstOrDefault().STORE_CODE;
                }
                Inventec.Common.Logging.LogSystem.Info("PatientCode: " + this.PatientCode);
            }

            if (!string.IsNullOrEmpty(this.PatientCode))
            {
                EMR.Filter.EmrTreatmentFilter filter = new EMR.Filter.EmrTreatmentFilter();
                filter.PATIENT_CODE__EXACT = this.PatientCode;
                this.lstTreatment = new BackendAdapter(new CommonParam()).Get<List<EMR_TREATMENT>>("api/EmrTreatment/Get", ApiConsumer.ApiConsumers.EmrConsumer, filter, null);
                this.lstTreatmentID = this.lstTreatment.Select(o => o.ID).ToList();
                Inventec.Common.Logging.LogSystem.Info("lstTreatment: " + Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => lstTreatment), lstTreatment));
            }

            this.room = BackendDataWorker.Get<V_HIS_ROOM>().FirstOrDefault(o => o.ID == this.currentModule.RoomId);

            isFirstLoad = true;
            SetDefaultValue();

            LoadEmrDocumentType();

            LoadPatientSignType();

            FillDatagctFormList();

            SetCaptionByLanguageKey();
            DisplayConfig = MapConfig();
            this.btnAttack.Enabled = !this.isStore;
            isFirstLoad = false;
        }

        private void InitControlState()
        {
            try
            {
                this.controlStateWorker = new HIS.Desktop.Library.CacheClient.ControlStateWorker();
                this.currentControlStateRDO = controlStateWorker.GetData(ControlStateConstant.MODULE_LINK);
                if (this.currentControlStateRDO != null && this.currentControlStateRDO.Count > 0)
                {
                    foreach (var item in this.currentControlStateRDO)
                    {
                        if (item.KEY == ControlStateConstant.CHECK_GROUP_TYPE)
                        {
                            checkGroupType.Checked = item.VALUE == "1";
                        }
                        else if (item.KEY == ControlStateConstant.CHECK_MERGE_DOC)
                        {
                            chkMergeDoc.Checked = item.VALUE == "1";
                        }
                        else if (item.KEY == ControlStateConstant.CHECK_MERGE)
                        {
                            chkMerge.Checked = item.VALUE == "1";
                        }
                        else if (item.KEY == chkDowloadGroup.Name)
                        {
                            chkDowloadGroup.Checked = item.VALUE == "1";
                        }
                        else if (item.KEY == chkNotFillZero.Name)
                        {
                            chkNotFillZero.Checked = item.VALUE == "1";
                        }
                        else if (item.KEY == chkAddPatientSign.Name)
                        {
                            chkAddPatientSign.Checked = item.VALUE == "1";
                        }
                        else if (item.KEY == layoutControlGroup4.Name)
                        {
                            layoutControlGroup4.Expanded = item.VALUE == "1";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void LoadEmrDocumentType()
        {
            try
            {
                EMR.Filter.EmrDocumentTypeFilter filter = new EmrDocumentTypeFilter();
                lstEmrType = new BackendAdapter(new CommonParam()).Get<List<EMR.EFMODEL.DataModels.EMR_DOCUMENT_TYPE>>(HIS.Desktop.Plugins.EmrDocument.EmrRequestUriStore.EMR_DOCUMENT_TYPE_GET, ApiConsumers.EmrConsumer, filter, null);

                List<ColumnInfo> columnInfos = new List<ColumnInfo>();
                columnInfos.Add(new ColumnInfo("DOCUMENT_TYPE_CODE", "", 50, 1));
                columnInfos.Add(new ColumnInfo("DOCUMENT_TYPE_NAME", "", 150, 2));
                ControlEditorADO controlEditorADO = new ControlEditorADO("DOCUMENT_TYPE_NAME", "ID", columnInfos, false, 200);
                ControlEditorLoader.Load(this.cboType, lstEmrType, controlEditorADO);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void LoadPatientSignType()
        {
            try
            {
                lstPatientSignType.Add(new PatientSignType() { Name = "Chưa ký", Type = PSType.Unsigned });
                lstPatientSignType.Add(new PatientSignType() { Name = "Đã ký", Type = PSType.Signers });
                lstPatientSignType.Add(new PatientSignType() { Name = "Phải ký", IsPatientMustSign = true, Type = PSType.PatientMustSign });
                List<ColumnInfo> columnInfos = new List<ColumnInfo>();
                columnInfos.Add(new ColumnInfo("Name", "", 150, 2));
                ControlEditorADO controlEditorADO = new ControlEditorADO("Name", "Type", columnInfos, false, 200);
                ControlEditorLoader.Load(this.cboStatusPatientSign, lstPatientSignType, controlEditorADO);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void SetCaptionByLanguageKey()
        {
            try
            {
                ////Khoi tao doi tuong resource
                Resources.ResourceLanguageManager.LanguageResource = new ResourceManager("HIS.Desktop.Plugins.EmrDocument.Resources.Lang", typeof(EmrDocumentForm).Assembly);

                ////Gan gia tri cho cac control editor co Text/Caption/ToolTip/NullText/NullValuePrompt/FindNullPrompt
                this.bar1.Text = Inventec.Common.Resource.Get.Value("EmrDocumentForm.bar1.Text", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.layoutControl1.Text = Inventec.Common.Resource.Get.Value("EmrDocumentForm.layoutControl1.Text", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.layoutControl3.Text = Inventec.Common.Resource.Get.Value("EmrDocumentForm.layoutControl3.Text", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.layoutControl2.Text = Inventec.Common.Resource.Get.Value("EmrDocumentForm.layoutControl2.Text", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.chkDowloadGroup.Properties.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.chkDowloadGroup.Properties.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.bar3.Text = Inventec.Common.Resource.Get.Value("EmrDocumentForm.bar3.Text", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.bbtnsearch.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.bbtnsearch.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.barButtonItem1.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.barButtonItem1.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.btnDelete.Text = Inventec.Common.Resource.Get.Value("EmrDocumentForm.btnDelete.Text", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.chkSTORE_CODE.Properties.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.chkSTORE_CODE.Properties.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.txtTreatmentCode.Properties.NullValuePrompt = Inventec.Common.Resource.Get.Value("EmrDocumentForm.txtTreatmentCode.Properties.NullValuePrompt", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.btnDownload.Text = Inventec.Common.Resource.Get.Value("EmrDocumentForm.btnDownload.Text", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.btnPrint.Text = Inventec.Common.Resource.Get.Value("EmrDocumentForm.btnPrint.Text", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.treeListColumn1.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.treeListColumn1.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.treeListColumn2.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.treeListColumn2.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.treeListColumn12.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.treeListColumn12.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.treeListColumn3.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.treeListColumn3.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.treeListColumn4.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.treeListColumn4.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.treeListColumnDOCUMENT_TYPE_NAME.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.treeListColumnDOCUMENT_TYPE_NAME.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.treeListColumn6.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.treeListColumn6.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.treeListColumn7.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.treeListColumn7.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.treeListColumn8.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.treeListColumn8.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.treeListColumn9.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.treeListColumn9.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.treeListColumn10.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.treeListColumn10.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.treeListColumn11.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.treeListColumn11.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.treeListColumn5.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.treeListColumn5.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                //this.toolTipItem1.Text = Inventec.Common.Resource.Get.Value("toolTipItem1.Text", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.checkGroupType.Properties.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.checkGroupType.Properties.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.checkIncludeDelete.Properties.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.checkIncludeDelete.Properties.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.chkMergeDoc.Properties.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.chkMergeDoc.Properties.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.grclStt.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.grclStt.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.grclUser.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.grclUser.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.grclTitle.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.grclTitle.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.grclDepartment.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.grclDepartment.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.gtclSignTime.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.gtclSignTime.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.grclRejectTime.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.grclRejectTime.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.grclRejectTime_LD.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.grclRejectTime_LD.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.gridColumn1.Caption = Inventec.Common.Resource.Get.Value("EmrDocumentForm.gridColumn1.Caption", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.btnSearch.Text = Inventec.Common.Resource.Get.Value("EmrDocumentForm.btnSearch.Text", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.cboType.Properties.NullText = Inventec.Common.Resource.Get.Value("EmrDocumentForm.cboType.Properties.NullText", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.layoutControlItem9.Text = Inventec.Common.Resource.Get.Value("EmrDocumentForm.layoutControlItem9.Text", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.layoutControlItem11.Text = Inventec.Common.Resource.Get.Value("EmrDocumentForm.layoutControlItem11.Text", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.lciIncludeDelete.OptionsToolTip.ToolTip = Inventec.Common.Resource.Get.Value("EmrDocumentForm.lciIncludeDelete.OptionsToolTip.ToolTip", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.lciIncludeDelete.Text = Inventec.Common.Resource.Get.Value("EmrDocumentForm.lciIncludeDelete.Text", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.lciCheckGroupType.OptionsToolTip.ToolTip = Inventec.Common.Resource.Get.Value("EmrDocumentForm.lciCheckGroupType.OptionsToolTip.ToolTip", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.lciCheckGroupType.Text = Inventec.Common.Resource.Get.Value("EmrDocumentForm.lciCheckGroupType.Text", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.layoutControlItem4.Text = Inventec.Common.Resource.Get.Value("EmrDocumentForm.layoutControlItem4.Text", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.layoutControlItem12.Text = Inventec.Common.Resource.Get.Value("EmrDocumentForm.layoutControlItem12.Text", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.layoutControlItem19.OptionsToolTip.ToolTip = Inventec.Common.Resource.Get.Value("EmrDocumentForm.layoutControlItem19.OptionsToolTip.ToolTip", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.layoutControlItem19.Text = Inventec.Common.Resource.Get.Value("EmrDocumentForm.layoutControlItem19.Text", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                this.Text = Inventec.Common.Resource.Get.Value("EmrDocumentForm.Text", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                if (this.currentModule != null && !string.IsNullOrEmpty(currentModule.text))
                {
                    this.Text = this.currentModule.text;
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void FillDatagctFormList()
        {
            try
            {
                Inventec.Common.Logging.LogSystem.Debug("FillDatagctFormList.1");
                WaitingManager.Show();
                SetCancelInfoColumnsVisible(this.isViewDeletedByControl && (IsStatusDaHuy() || checkIncludeDelete.Checked));

                if (checkGroupType.Checked)
                {
                    LoadPaging(new CommonParam());
                }
                else
                {
                    int numPageSize = 0;
                    if (ucPagingDocument.pagingGrid != null)
                    {
                        numPageSize = ucPagingDocument.pagingGrid.PageSize;
                    }
                    else
                    {

                        numPageSize = ConfigApplicationWorker.Get<int>("CONFIG_KEY__NUM_PAGESIZE");
                    }

                    LoadPaging(new CommonParam(0, numPageSize));

                    CommonParam param = new CommonParam();
                    param.Limit = rowCount;
                    param.Count = dataTotal;
                    ucPagingDocument.Init(LoadPaging, param, numPageSize, this.treeListDocument);
                }
                WaitingManager.Hide();
                Inventec.Common.Logging.LogSystem.Debug("FillDatagctFormList.2");
            }
            catch (Exception ex)
            {
                LogSystem.Error(ex);
                WaitingManager.Hide();
            }
        }

        bool IsMergeDocument = false;
        private void LoadPaging(object param)
        {
            try
            {
                startPage = ((CommonParam)param).Start ?? 0;
                int limit = ((CommonParam)param).Limit ?? 0;
                CommonParam paramCommon = null;
                Inventec.Core.ApiResultObject<List<EmrDocumentADO>> apiResult = null;
                listData = new List<EmrDocumentADO>();
                lstDataPage = new List<EmrDocumentADO>();
                IsMergeDocument = false;
                BindingList<EmrDocumentADO> records = new BindingList<EmrDocumentADO>();

                long TreatmentId = 0;

                Inventec.Common.Logging.LogSystem.Debug("LoadPaging.1");
                EMR.Filter.EmrTreatmentFilter Emrfilter = new EMR.Filter.EmrTreatmentFilter();
                //Chi loc theo ma luu tru khi ho so THUC SU co ma luu tru; khong co thi roi ve ma dieu tri,
                //tranh gui EmrTreatment/Get voi filter trong.
                bool filterByStoreCode = chkSTORE_CODE.Checked && !String.IsNullOrWhiteSpace(emrTreatmentStoreCode);
                if (filterByStoreCode)
                {
                    Emrfilter.STORE_CODE__EXACT = emrTreatmentStoreCode;
                }

                if (!string.IsNullOrEmpty(txtTreatmentCode.Text))
                {
                    string code = txtTreatmentCode.Text.Trim();
                    if (code.Length == 7 || chkNotFillZero.Checked)
                    {
                        txtTreatmentCode.Text = code;
                    }
                    else if ((code.Length < 12 && code.Length != 7) || !chkNotFillZero.Checked)
                    {
                        code = string.Format("{0:000000000000}", Convert.ToInt64(code));
                        txtTreatmentCode.Text = code;
                    }

                    if (!filterByStoreCode)
                    {
                        Emrfilter.TREATMENT_CODE__EXACT = code;
                    }
                }

                if (this.treatmentCodes != null && this.treatmentCodes.Count > 0)
                {
                    Emrfilter.TREATMENT_CODEs = this.treatmentCodes;
                }

                //CHOT CHAN 1: khong xac dinh duoc ho so dieu tri thi KHONG goi API.
                //Truoc day EmrTreatment/Get va EmrDocument/GetView van duoc goi voi filter trong
                //(payload chi co IS_DELETE + ORDER_FIELD) -> backend quet ca bang, may tram treo.
                bool hasTreatmentFilter = !String.IsNullOrWhiteSpace(Emrfilter.TREATMENT_CODE__EXACT)
                    || !String.IsNullOrWhiteSpace(Emrfilter.STORE_CODE__EXACT)
                    || (Emrfilter.TREATMENT_CODEs != null && Emrfilter.TREATMENT_CODEs.Count > 0);
                if (!hasTreatmentFilter)
                {
                    string msgNoTreatment = (String.IsNullOrWhiteSpace(this.treatmentCode) && this._TreatmentId > 0)
                        ? String.Format("Không tìm thấy hồ sơ điều trị (ID {0}) trên hệ thống EMR. Vui lòng kiểm tra lại.", this._TreatmentId)
                        : "Chưa có mã điều trị. Vui lòng nhập mã điều trị để xem văn bản.";
                    StopLoadWithoutTreatment(msgNoTreatment);
                    return;
                }

                Inventec.Common.Logging.LogSystem.Debug("LoadPaging.1.1");

                var treatments = new BackendAdapter(new CommonParam()).Get<List<EMR_TREATMENT>>("api/EmrTreatment/Get", ApiConsumer.ApiConsumers.EmrConsumer, Emrfilter, null);

                Inventec.Common.Logging.LogSystem.Debug("LoadPaging.1.2");

                //CHOT CHAN 2: ma dieu tri phai ton tai tren EMR (EMR_TREATMENT). Khong co thi bao nguoi dung
                //va dung, KHONG goi EmrDocument/GetView.
                if (treatments == null || treatments.Count == 0)
                {
                    string codeNotFound = !String.IsNullOrWhiteSpace(Emrfilter.TREATMENT_CODE__EXACT) ? Emrfilter.TREATMENT_CODE__EXACT
                        : (!String.IsNullOrWhiteSpace(Emrfilter.STORE_CODE__EXACT) ? ("mã lưu trữ " + Emrfilter.STORE_CODE__EXACT)
                        : String.Join(", ", Emrfilter.TREATMENT_CODEs));
                    StopLoadWithoutTreatment(String.Format("Không tìm thấy hồ sơ điều trị {0} trên hệ thống EMR. Vui lòng kiểm tra lại mã điều trị.", codeNotFound));
                    return;
                }

                if (treatments != null && treatments.Count > 0)
                {
                    Inventec.Common.Logging.LogSystem.Debug("LoadPaging.1.3");
                    if (!chkSTORE_CODE.Checked)
                    {
                        TreatmentId = treatments.FirstOrDefault().ID;
                    }
                    else
                    {
                        lstTreatmentID_Treatment = treatments.Select(o => o.ID).ToList();
                    }
                }

                Inventec.Common.Logging.LogSystem.Debug("LoadPaging.1.4");
                Inventec.Common.Logging.LogSystem.Debug("LoadPaging.2");
                if (Config.ConfigKey.IsStoredMustReqToView && treatments != null && treatments.Count == 1 && treatments[0].STORE_TIME != null)
                {
                    TreatmentCheckViewerSDO data = new TreatmentCheckViewerSDO();
                    data.TreatmentId = treatments[0].ID;
                    data.IsRoomLT = room != null ? room.ROOM_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_ROOM_TYPE.ID__LT : false;
                    data.RoomCode = room != null ? room.ROOM_CODE : null;
                    data.DepartmentCode = room != null ? room.DEPARTMENT_CODE : null;
                    var resultData = new BackendAdapter(paramCommon).Post<bool>("api/EmrTreatment/CheckViewer", ApiConsumers.EmrConsumer, data, paramCommon);
                    if (!resultData)
                    {
                        WaitingManager.Hide();
                        DevExpress.XtraEditors.XtraMessageBox.Show(string.Format("Bệnh án {0} đã được lưu trữ bạn sẽ không thể xem được chi tiết bệnh án.", treatments[0].TREATMENT_CODE), Resources.ResourceMessage.ThongBao, System.Windows.Forms.MessageBoxButtons.OK);
                        if (isFirstLoad)
                            this.Close();
                        return;
                    } 
                }
                paramCommon = (checkGroupType.Checked) ? new CommonParam() : new CommonParam(startPage, limit);
                #region
                if ((chkMergeDoc.Checked || chkMerge.Checked) && !IsStatusDaHuy())
                {
                    Inventec.Common.Logging.LogSystem.Debug("LoadPaging.3.1");
                    EmrDocumentMergeViewFilter filter = new EmrDocumentMergeViewFilter();

                    SetFilterNavBar(TreatmentId, ref filter);
                    if (chkSTORE_CODE.Checked)
                    {
                        filter.TREATMENT_ID = null;
                        filter.TREATMENT_IDs = lstTreatmentID_Treatment;
                    }
                    filter.ORDER_DIRECTION = "DESC";
                    filter.ORDER_FIELD = "NUM_ORDER";
                    filter.ORDER_DIRECTION1 = "ASC";
                    filter.ORDER_FIELD1 = "DOCUMENT_GROUP_NUM_ORDER";
                    filter.ORDER_DIRECTION2 = "ASC";
                    filter.ORDER_FIELD2 = "HIS_ORDER";
                    filter.ORDER_DIRECTION3 = "ASC";
                    filter.ORDER_FIELD3 = "DOCUMENT_TIME";
                    filter.ORDER_DIRECTION4 = "ASC";
                    filter.ORDER_FIELD4 = "CREATE_TIME";

                    Inventec.Common.Logging.LogSystem.Debug(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => filter), filter));

                    //Bao dam luon co dieu kien ho so khi goi GetView: SetFilterNavBar khong gan duoc
                    //thi dung chinh danh sach ho so vua xac thuc tren EMR o tren (treatments).
                    if (!HasTreatmentCondition(filter.TREATMENT_ID, filter.TREATMENT_IDs))
                    {
                        filter.TREATMENT_IDs = treatments.Select(o => o.ID).Distinct().ToList();
                    }
                    apiResult = new BackendAdapter(paramCommon).GetRO<List<EmrDocumentADO>>(HIS.Desktop.Plugins.EmrDocument.EmrRequestUriStore.EMR_DOCUMENT_GET_MERGE_VIEW, ApiConsumers.EmrConsumer, filter, paramCommon);

                    Inventec.Common.Logging.LogSystem.Debug("LoadPaging.4.1");

                    Inventec.Common.Logging.LogSystem.Debug(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => apiResult), apiResult));
                    IsMergeDocument = true;
                }
                else
                {
                    Inventec.Common.Logging.LogSystem.Debug("LoadPaging.3.2");
                    EmrDocumentViewFilter filter = new EmrDocumentViewFilter();
                    SetFilterNavBar(TreatmentId, ref filter);
                    if (chkSTORE_CODE.Checked)
                    {
                        filter.TREATMENT_ID = null;
                        filter.TREATMENT_IDs = lstTreatmentID_Treatment;
                    }
                    filter.ORDER_DIRECTION = "DESC";
                    filter.ORDER_FIELD = "NUM_ORDER";
                    filter.ORDER_DIRECTION1 = "ASC";
                    filter.ORDER_FIELD1 = "DOCUMENT_GROUP_NUM_ORDER";
                    filter.ORDER_DIRECTION2 = "ASC";
                    filter.ORDER_FIELD2 = "HIS_ORDER";
                    filter.ORDER_DIRECTION3 = "ASC";
                    filter.ORDER_FIELD3 = "DOCUMENT_TIME";
                    filter.ORDER_DIRECTION4 = "ASC";
                    filter.ORDER_FIELD4 = "CREATE_TIME";

                    Inventec.Common.Logging.LogSystem.Debug(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => filter), filter));

                    //Bao dam luon co dieu kien ho so khi goi GetView: SetFilterNavBar khong gan duoc
                    //thi dung chinh danh sach ho so vua xac thuc tren EMR o tren (treatments).
                    if (!HasTreatmentCondition(filter.TREATMENT_ID, filter.TREATMENT_IDs))
                    {
                        filter.TREATMENT_IDs = treatments.Select(o => o.ID).Distinct().ToList();
                    }
                    apiResult = new BackendAdapter(paramCommon).GetRO<List<EmrDocumentADO>>(HIS.Desktop.Plugins.EmrDocument.EmrRequestUriStore.EMR_DOCUMENT_GET_VIEW, ApiConsumers.EmrConsumer, filter, paramCommon);
                    Inventec.Common.Logging.LogSystem.Debug(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => apiResult), apiResult));

                    Inventec.Common.Logging.LogSystem.Debug("LoadPaging.4.2");
                }
                Inventec.Common.Logging.LogSystem.Debug("LoadPaging.5");
                #endregion
                if (apiResult != null)
                {
                    #region API RESULT
                    Inventec.Common.Logging.LogSystem.Debug("LoadPaging.6");
                    string documentTreatmentIdKXD = "_____KXD_____";
                    string documentTypeCodeKXD = "____KXD____";
                    string documentGroupCodeKXD = "__KXD__";

                    listData = apiResult.Data;
                    if (listData != null && listData.Count > 0)
                    {
                        listData = listData.Where(o => o.IS_OUTSIDE_TREATMENT != 1).ToList();
                        MarkDuplicateDocuments(listData);
                    }

                    long order = 1;

                    List<EmrDocumentADO> LstDataNew = new List<EmrDocumentADO>();

                    if (string.IsNullOrEmpty(txtTreatmentCode.Text) && this.lstTreatment != null && this.lstTreatment.Count > 1)
                    {
                        Inventec.Common.Logging.LogSystem.Debug("LoadPaging.7");
                        if (checkGroupType.Checked && listData != null && listData.Count > 0)
                        {
                            List<EmrDocumentADO> listTypes = new List<EmrDocumentADO>();
                            List<EmrDocumentADO> listGroups = new List<EmrDocumentADO>();

                            foreach (var item in this.lstTreatment)
                            {
                                var GroupByTreatmentId = listData.Where(o => o.TREATMENT_ID == item.ID).GroupBy(g => g.TREATMENT_ID).ToList();

                                string strtreatmentKey = String.Format("{0}", !string.IsNullOrEmpty(item.TREATMENT_CODE) ? item.TREATMENT_CODE : documentTreatmentIdKXD);

                                var lstCheck = listData.Where(o => o.TREATMENT_ID == item.ID).ToList();
                                if (lstCheck != null && lstCheck.Count > 0)
                                {
                                    listData.Add(new EmrDocumentADO()
                                    {
                                        ID = -1,
                                        DOCUMENT_DISPLAY = String.Format("{0} - {1}", item.TREATMENT_CODE, Inventec.Common.DateTime.Convert.TimeNumberToDateString(item.IN_TIME)),
                                        CHILD_KEY = strtreatmentKey,
                                        PARENT_KEY = "",
                                        CUSTOM_NUM_ORDER = (order),
                                        SIGNERS = "a"
                                    });
                                }

                                foreach (var i in GroupByTreatmentId)
                                {
                                    var GroupByTypes = i.GroupBy(g => g.DOCUMENT_TYPE_ID).ToList();
                                    foreach (var g in GroupByTypes)
                                    {
                                        int count = g.Count();

                                        string strTypeKey = String.Format("{0}__{1}", !String.IsNullOrEmpty(g.ToList().First().DOCUMENT_TYPE_CODE) ? g.ToList().First().DOCUMENT_TYPE_CODE : documentTypeCodeKXD, order);
                                        if (!listData.Exists(e => e.CHILD_KEY == strTypeKey))
                                        {
                                            listData.Add(new EmrDocumentADO()
                                            {
                                                DOCUMENT_DISPLAY = String.Format("Loại: {0}({1})", !String.IsNullOrEmpty(g.ToList().First().DOCUMENT_TYPE_NAME) ? g.ToList().First().DOCUMENT_TYPE_NAME : "Không xác định", count),
                                                CHILD_KEY = strTypeKey,
                                                PARENT_KEY = !string.IsNullOrEmpty(txtTreatmentCode.Text) ? "" : strtreatmentKey,
                                                CUSTOM_NUM_ORDER = (order)
                                            });
                                        }

                                        var listByGroups = g.ToList();
                                        foreach (var itemBG in listByGroups)
                                        {
                                            var docGroupC = (this.currentDocumentGroups != null && currentDocumentGroups.Count > 0 && itemBG.DOCUMENT_GROUP_ID.HasValue && itemBG.DOCUMENT_GROUP_ID.Value > 0) ? this.currentDocumentGroups.Where(t => t.ID == itemBG.DOCUMENT_GROUP_ID.Value).FirstOrDefault() : null;
                                            if (docGroupC != null && !String.IsNullOrEmpty(docGroupC.VIR_PATH))
                                            {
                                                var arrSplit = docGroupC.VIR_PATH.Split(new string[] { "/" }, StringSplitOptions.RemoveEmptyEntries);
                                                if (arrSplit != null && arrSplit.Count() < 10)
                                                {
                                                    for (int iii = 0; iii < 10 - arrSplit.Count(); iii++)
                                                    {
                                                        itemBG.CUSTOM_BY_GROUP_NUM_ORDER += "0000000000000000";
                                                    }
                                                }
                                                var docGroupCCs = (this.currentDocumentGroups != null && currentDocumentGroups.Count > 0) ? this.currentDocumentGroups.Where(t => (docGroupC.VIR_PATH + "/").Contains("/" + t.ID + "/")).OrderBy(t => t.NUM_ORDER).ToList() : null;
                                                itemBG.CUSTOM_BY_GROUP_NUM_ORDER += ((docGroupCCs != null && docGroupCCs.Count > 0) ? String.Join("0000000000000000", docGroupCCs.Select(t => (t.NUM_ORDER.HasValue ? (String.Format("{0:0000000000000000}", t.NUM_ORDER) + "") : "9999999999999999"))) : "");
                                            }
                                        }

                                        listByGroups = listByGroups.OrderBy(o => o.CUSTOM_BY_GROUP_NUM_ORDER).ThenBy(o => o.SortDocTime).ThenBy(o => o.SortCreateTime).ThenBy(o => o.DupRank).ToList();

                                        listByGroups.ForEach(o =>
                                        {
                                            var docGroup = (this.currentDocumentGroups != null && currentDocumentGroups.Count > 0 && o.DOCUMENT_GROUP_ID.HasValue && o.DOCUMENT_GROUP_ID.Value > 0) ? this.currentDocumentGroups.Where(t => t.ID == o.DOCUMENT_GROUP_ID.Value).FirstOrDefault() : null;
                                            string strChildKeyGroup = String.Format("{0}____{1}", o.DOCUMENT_TYPE_CODE, docGroup != null ? docGroup.VIR_PATH + "/" : documentGroupCodeKXD);
                                            if (docGroup != null && this.currentDocumentGroups != null && !listData.Exists(p => p.CHILD_KEY == strChildKeyGroup))
                                            {
                                                //Kiểm tra nếu có nhóm văn bản thì cần kiểm tra tiếp nhóm văn bản đó có văn bản cha nào không
                                                //Nếu có thì cần tái hiện lại cây nhóm văn bản và gắn trong loại, văn bản sẽ được gắn vào nhóm văn bản lá
                                                var groupCheckParents = this.currentDocumentGroups != null ? this.currentDocumentGroups.Where(t => t.VIR_PATH != null && ("/" + docGroup.VIR_PATH + "/").Contains("/" + t.ID + "/")).OrderBy(t => t.NUM_ORDER).ToList() : null;
                                                if (groupCheckParents != null && groupCheckParents.Count > 0)
                                                {
                                                    int count11 = listData.Where(p => p.DOCUMENT_GROUP_ID == o.DOCUMENT_GROUP_ID && p.DOCUMENT_TYPE_NAME == o.DOCUMENT_TYPE_NAME).Count();
                                                    foreach (var itemgroupParent in groupCheckParents)
                                                    {
                                                        string strChildKeyGroupChild = String.Format("{0}____{1}", o.DOCUMENT_TYPE_CODE, itemgroupParent.VIR_PATH + "/");
                                                        string strChildKeyGroupParent = (itemgroupParent.PARENT_ID == null || itemgroupParent.PARENT_ID == 0) ? strTypeKey : String.Format("{0}____{1}", o.DOCUMENT_TYPE_CODE, itemgroupParent.PARENT_PATH + "/");

                                                        string cus1 = "";
                                                        var arrSplit1 = itemgroupParent.VIR_PATH.Split(new string[] { "/" }, StringSplitOptions.RemoveEmptyEntries);
                                                        if (arrSplit1 != null && arrSplit1.Count() < 10)
                                                        {
                                                            for (int iii = 0; iii < 10 - arrSplit1.Count(); iii++)
                                                            {
                                                                cus1 += "0000000000000000";
                                                            }
                                                        }

                                                        var docGroupCCs = (this.currentDocumentGroups != null && currentDocumentGroups.Count > 0) ? this.currentDocumentGroups.Where(t => (itemgroupParent.VIR_PATH + "/").Contains("/" + t.ID + "/")).OrderBy(t => t.NUM_ORDER).ToList() : null;
                                                        cus1 += ((docGroupCCs != null && docGroupCCs.Count > 0) ? String.Join("0000000000000000", docGroupCCs.Select(t => (t.NUM_ORDER.HasValue ? (String.Format("{0:0000000000000000}", t.NUM_ORDER) + "") : "9999999999999999"))) : "");

                                                        if (!listData.Exists(e => e.CHILD_KEY == strChildKeyGroupChild))
                                                        {
                                                            listData.Add(new EmrDocumentADO()
                                                            {
                                                                DOCUMENT_DISPLAY = (itemgroupParent.IS_LEAF.HasValue && itemgroupParent.IS_LEAF == 1) ? String.Format("{0}({1})", o.DOCUMENT_GROUP_NAME, count11) : itemgroupParent.DOCUMENT_GROUP_NAME,
                                                                CHILD_KEY = strChildKeyGroupChild,
                                                                PARENT_KEY = strChildKeyGroupParent,
                                                                CUSTOM_NUM_ORDER = (order),
                                                                DOCUMENT_GROUP_NUM_ORDER = itemgroupParent.NUM_ORDER,
                                                                CUSTOM_BY_GROUP_NUM_ORDER = cus1
                                                            });
                                                        }
                                                    }
                                                }
                                                else
                                                {
                                                    int count1 = listData.Where(p => p.DOCUMENT_GROUP_ID == o.DOCUMENT_GROUP_ID && p.DOCUMENT_TYPE_NAME == o.DOCUMENT_TYPE_NAME).Count();

                                                    string cus1 = "";
                                                    var arrSplit1 = docGroup.VIR_PATH.Split(new string[] { "/" }, StringSplitOptions.RemoveEmptyEntries);
                                                    if (arrSplit1 != null && arrSplit1.Count() < 10)
                                                    {
                                                        for (int iii = 0; iii < 10 - arrSplit1.Count(); iii++)
                                                        {
                                                            cus1 += "0000000000000000";
                                                        }
                                                    }

                                                    var docGroupCCs = (this.currentDocumentGroups != null && currentDocumentGroups.Count > 0) ? this.currentDocumentGroups.Where(t => (docGroup.VIR_PATH + "/").Contains("/" + t.ID + "/")).OrderBy(t => t.NUM_ORDER).ToList() : null;
                                                    cus1 += ((docGroupCCs != null && docGroupCCs.Count > 0) ? String.Join("0000000000000000", docGroupCCs.Select(t => (t.NUM_ORDER.HasValue ? (String.Format("{0:0000000000000000}", t.NUM_ORDER) + "") : ""))) : "");
                                                    if (!listData.Exists(e => e.CHILD_KEY == strChildKeyGroup))
                                                    {
                                                        listData.Add(new EmrDocumentADO()
                                                        {
                                                            DOCUMENT_DISPLAY = String.Format("{0}({1})", o.DOCUMENT_GROUP_NAME, count1),
                                                            CHILD_KEY = strChildKeyGroup,
                                                            PARENT_KEY = strTypeKey,
                                                            CUSTOM_NUM_ORDER = (order),
                                                            DOCUMENT_GROUP_NUM_ORDER = docGroup.NUM_ORDER,
                                                            CUSTOM_BY_GROUP_NUM_ORDER = cus1
                                                        });
                                                    }
                                                }
                                            }
                                         
                                            o.DOCUMENT_DISPLAY = o.DOCUMENT_NAME;
                                            o.CUSTOM_NUM_ORDER = order;
                                            o.PARENT_KEY = (docGroup != null) ? strChildKeyGroup : strTypeKey;
                                            o.CHILD_KEY = String.Format("{0}____{1}____{2}____{3}", o.TREATMENT_CODE, o.DOCUMENT_TYPE_CODE, o.DOCUMENT_GROUP_CODE, o.DOCUMENT_CODE);

                                            order++;
                                        });
                                    }
                                }
                                listData = listData.OrderByDescending(o => o.NUM_ORDER).ThenBy(o => o.CUSTOM_BY_GROUP_NUM_ORDER).ThenBy(o => o.SortDocTime).ThenBy(o => o.SortCreateTime).ThenBy(o => o.DupRank).ToList();
                            }
                        }
                        else if (listData != null && listData.Count > 0)
                        {
                            order = 1;

                            foreach (var item in this.lstTreatment)
                            {
                                var lstCheck = PlaceOlderDuplicatesUnderNewest(listData.Where(o => o.TREATMENT_ID == item.ID).ToList());

                                if (lstCheck != null && lstCheck.Count > 0)
                                {
                                    string strtreatmentKey = String.Format("{0}", !string.IsNullOrEmpty(item.TREATMENT_CODE) ? item.TREATMENT_CODE : documentTreatmentIdKXD);
                                    LstDataNew.Add(new EmrDocumentADO()
                                    {
                                        DOCUMENT_DISPLAY = String.Format("{0} - {1}", item.TREATMENT_CODE, Inventec.Common.DateTime.Convert.TimeNumberToDateString(item.IN_TIME)),
                                        CHILD_KEY = strtreatmentKey,
                                        PARENT_KEY = "",
                                        CUSTOM_NUM_ORDER = (order)
                                    });
                                    LstDataNew.AddRange(lstCheck);

                                    LstDataNew.ForEach(o =>
                                        {
                                            if (o.ID > 0 && o.TREATMENT_CODE == item.TREATMENT_CODE)
                                            {
                                                o.DOCUMENT_DISPLAY = o.DOCUMENT_NAME;
                                                o.CUSTOM_NUM_ORDER = order;
                                                o.PARENT_KEY = strtreatmentKey;
                                                o.CHILD_KEY = String.Format("{0}____{1}____{2}____{3}", o.TREATMENT_CODE, o.DOCUMENT_TYPE_CODE, o.DOCUMENT_GROUP_CODE, o.DOCUMENT_CODE);
                                                order++;
                                            }
                                        });
                                }
                            }
                        }
                        Inventec.Common.Logging.LogSystem.Debug("LoadPaging.8");
                    }
                    else
                    {
                        Inventec.Common.Logging.LogSystem.Debug("LoadPaging.9");
                        if (checkGroupType.Checked && listData != null && listData.Count > 0)
                        {
                            var listDataSnapshot = listData.ToList(); // snapshot để GroupBy không bị ảnh hưởng

                            var groupByTypes = listDataSnapshot.GroupBy(g => g.DOCUMENT_TYPE_ID).ToList();
                            foreach (var group in groupByTypes)
                            {
                                var firstItem = group.FirstOrDefault();
                                if (firstItem == null) continue;

                                int count = group.Count();
                                string typeCode = !string.IsNullOrEmpty(firstItem.DOCUMENT_TYPE_CODE) ? firstItem.DOCUMENT_TYPE_CODE : documentTypeCodeKXD;
                                string typeName = !string.IsNullOrEmpty(firstItem.DOCUMENT_TYPE_NAME) ? firstItem.DOCUMENT_TYPE_NAME : "Không xác định";
                                string typeKey = typeCode;

                                // Thêm node loại
                                listData.Add(new EmrDocumentADO
                                {
                                    DOCUMENT_DISPLAY = string.Format("Loại: {0}({1})", typeName, count),
                                    CHILD_KEY = typeKey,
                                    PARENT_KEY = "",
                                    CUSTOM_NUM_ORDER = order
                                });

                                // Duyệt các văn bản theo loại
                                var documents = group.ToList();
                              

                                foreach (var doc in documents)
                                {
                                    string customGroupOrder = BuildGroupOrder(doc.DOCUMENT_GROUP_ID);
                                    doc.CUSTOM_BY_GROUP_NUM_ORDER = customGroupOrder;
                                }

                                documents = documents
                                      .OrderBy(d => d.CUSTOM_BY_GROUP_NUM_ORDER)
                                      .ThenBy(d => d.SortDocTime)
                                      .ThenBy(d => d.SortCreateTime)
                                      .ThenBy(d => d.DupRank)
                                      .ToList();

                                foreach (var doc in documents)
                                {
                                    var docGroup = currentDocumentGroups.FirstOrDefault(g => g.ID == doc.DOCUMENT_GROUP_ID);
                                    string groupKey = string.Format("{0}____{1}/", doc.DOCUMENT_TYPE_CODE, (docGroup != null ? docGroup.VIR_PATH : documentGroupCodeKXD));

                                    // Nếu chưa tồn tại node nhóm văn bản
                                    if (docGroup != null && !listData.Exists(p => p.CHILD_KEY == groupKey))
                                    {
                                        var parentGroups = GetParentGroups(docGroup);

                                        foreach (var parent in parentGroups)
                                        {
                                            string parentKey = parent.PARENT_ID == null || parent.PARENT_ID == 0
                                                ? typeKey
                                                : string.Format("{0}____{1}/", doc.DOCUMENT_TYPE_CODE, parent.PARENT_PATH);

                                            string childKey = string.Format("{0}____{1}/", doc.DOCUMENT_TYPE_CODE, parent.VIR_PATH);
                                            string groupDisplay = parent.IS_LEAF == 1 ? string.Format("{0}({1})", doc.DOCUMENT_GROUP_NAME, documents.Count(d => d.DOCUMENT_GROUP_ID == doc.DOCUMENT_GROUP_ID)) : parent.DOCUMENT_GROUP_NAME;
                                            string customOrder = BuildGroupOrder(parent.ID);

                                            if (!listData.Exists(p => p.CHILD_KEY == childKey))
                                            {
                                                listData.Add(new EmrDocumentADO
                                                {
                                                    DOCUMENT_DISPLAY = groupDisplay,
                                                    CHILD_KEY = childKey,
                                                    PARENT_KEY = parentKey,
                                                    CUSTOM_NUM_ORDER = order,
                                                    DOCUMENT_GROUP_NUM_ORDER = parent.NUM_ORDER,
                                                    CUSTOM_BY_GROUP_NUM_ORDER = customOrder
                                                });
                                            }
                                        }
                                    }
                                   

                                    // Cập nhật văn bản
                                    doc.DOCUMENT_DISPLAY = doc.DOCUMENT_NAME;
                                    doc.CUSTOM_NUM_ORDER = order;
                                    doc.PARENT_KEY = docGroup != null ? groupKey : typeKey;
                                    doc.CHILD_KEY = string.Format("{0}____{1}____{2}", doc.DOCUMENT_TYPE_CODE, doc.DOCUMENT_GROUP_CODE, doc.DOCUMENT_CODE);
                                    order++;
                                }
                            }

                            // Sắp xếp lại toàn bộ
                            listData = listData
                                .OrderByDescending(d => d.NUM_ORDER)
                                .ThenBy(d => d.CUSTOM_BY_GROUP_NUM_ORDER)
                                .ThenBy(d => d.SortDocTime)
                                .ThenBy(d => d.SortCreateTime)
                                .ThenBy(d => d.DupRank)
                                .ToList();
                        }
                        else if (listData != null && listData.Count > 0)
                        {
                            order = 1;
                            listData = PlaceOlderDuplicatesUnderNewest(listData);
                            listData.ForEach(o =>
                            {
                                o.DOCUMENT_DISPLAY = o.DOCUMENT_NAME;
                                o.CUSTOM_NUM_ORDER = order;
                                o.PARENT_KEY = "";
                                o.CHILD_KEY = String.Format("{0}____{1}____{2}", o.DOCUMENT_TYPE_CODE, o.DOCUMENT_GROUP_CODE, o.DOCUMENT_CODE);
                                order++;
                            });
                        }
                        Inventec.Common.Logging.LogSystem.Debug("LoadPaging.10");
                    }
                    #endregion
                    Inventec.Common.Logging.LogSystem.Debug("LoadPaging.11");
                    if (listData != null && listData.Count > 0)
                    {
                        Inventec.Common.Logging.LogSystem.Debug("LoadPaging.12");
                        lstDataPage = listData.Where(o => o.ID > 0).OrderBy(p => p.CUSTOM_NUM_ORDER).ToList();
                    }
                    treeListDocument.ParentFieldName = "PARENT_KEY";
                    treeListDocument.KeyFieldName = "CHILD_KEY";

                    if (LstDataNew != null && LstDataNew.Count > 0)
                    {
                        records = new BindingList<EmrDocumentADO>(LstDataNew);
                    }
                    else if (listData != null && listData.Count > 0)
                    {
                        records = new BindingList<EmrDocumentADO>(listData);
                    }
                    treeListDocument.DataSource = records;

                    treeListDocument.Focus();
                    treeListDocument.CollapseAll();

                    rowCount = (listData == null ? 0 : listData.Count);
                    dataTotal = (apiResult.Param == null ? 0 : apiResult.Param.Count ?? 0);
                    if (dataTotal < rowCount)
                    {
                        dataTotal = rowCount;
                    }
                     
                    pictureEdit1.Image = imageCheck.Images[0];
                    Inventec.Common.Logging.LogSystem.Debug("LoadPaging.13");
                    this.layoutControl1.Refresh();

                }
            }
            catch (Exception ex)
            {
                LogSystem.Error(ex);
            }
        }

        /// <summary>
        /// Co dieu kien ho so dieu tri (1 ID hoac danh sach ID) de loc van ban hay khong.
        /// </summary>
        private bool HasTreatmentCondition(long? treatmentId, List<long> treatmentIds)
        {
            return (treatmentId.HasValue && treatmentId.Value > 0) || (treatmentIds != null && treatmentIds.Count > 0);
        }

        /// <summary>
        /// Dung tai van ban khi khong xac dinh duoc ho so dieu tri: xoa luoi, dua so dong ve 0 va bao nguoi dung.
        /// KHONG goi bat ky API nao o day.
        /// </summary>
        private void StopLoadWithoutTreatment(string message)
        {
            try
            {
                listData = new List<EmrDocumentADO>();
                lstDataPage = new List<EmrDocumentADO>();
                treeListDocument.DataSource = new BindingList<EmrDocumentADO>();
                rowCount = 0;
                dataTotal = 0;
                Inventec.Common.Logging.LogSystem.Warn("EmrDocumentForm.LoadPaging: khong goi API vi khong xac dinh duoc ho so dieu tri. " + message);
                WaitingManager.Hide();
                DevExpress.XtraEditors.XtraMessageBox.Show(message, Resources.ResourceMessage.ThongBao, System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }
        
        private string BuildGroupOrder(long? groupId)
        {
            try
            {
                if (groupId == null || groupId == 0 || currentDocumentGroups == null) return "";

                var group = currentDocumentGroups.FirstOrDefault(g => g.ID == groupId.Value);
                if (group == null || string.IsNullOrEmpty(group.VIR_PATH)) return "";

                var segments = group.VIR_PATH.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
                var pad = new string('0', 16);
                string result = new string('0', (10 - segments.Length) * 16);

                var hierarchy = currentDocumentGroups
                    .Where(g => (string.Format("{0}/", group.VIR_PATH)).Contains(string.Format("/{0}/", g.ID)))
                    .OrderBy(g => g.NUM_ORDER)
                    .Select(g => g.NUM_ORDER.HasValue
                        ? g.NUM_ORDER.Value.ToString("0000000000000000")
                        : "9999999999999999");

                result += string.Join("", hierarchy);
                return result;
            }
            catch (Exception ex)
            {
                LogSystem.Error(ex);
            }
            return "";
        }

        private List<EMR_DOCUMENT_GROUP> GetParentGroups(EMR_DOCUMENT_GROUP group)
        {
            if (group == null || string.IsNullOrEmpty(group.VIR_PATH) || currentDocumentGroups == null)
                return new List<EMR_DOCUMENT_GROUP>();

            return currentDocumentGroups
                .Where(g => string.Format("/{0}/", group.VIR_PATH).Contains(string.Format("/{0}/", g.ID)))
                .OrderBy(g => g.NUM_ORDER)
                .ToList();
        }

        private void SetFilterNavBar(long treatmentId, ref EmrDocumentViewFilter filter)
        {
            try
            {
                //filter.KEY_WORD = txtSearch.Text.Trim();
                if (cboStatus.EditValue == "Tất cả")
                {
                    filter.HAS_NEXT_SIGNER_OR_NOT_SIGNERS = null;
                    filter.HAS_REJECTER = null;
                }
                else if (cboStatus.EditValue == "Đã hoàn thành")
                {
                    filter.HAS_NEXT_SIGNER_OR_NOT_SIGNERS = false;
                    filter.HAS_REJECTER = false;
                    filter.IS_DELETE = false;
                }
                else if (cboStatus.EditValue == "Đang ký")
                {
                    filter.HAS_NEXT_SIGNER_OR_NOT_SIGNERS = true;
                    filter.HAS_REJECTER = false;
                    filter.IS_DELETE = false;
                }
                else if (cboStatus.EditValue == "Từ chối ký")
                {
                    filter.HAS_REJECTER = true;
                    filter.IS_DELETE = false;
                }
                else if (IsStatusDaHuy())
                {
                    filter.HAS_NEXT_SIGNER_OR_NOT_SIGNERS = null;
                    filter.HAS_REJECTER = null;
                    filter.IS_DELETE = true;
                }

                if (!checkIncludeDelete.Checked && !IsStatusDaHuy())
                {
                    filter.IS_DELETE = false;
                }

                if (this.treatmentIds != null && this.treatmentIds.Count > 0)
                {
                    filter.TREATMENT_IDs = this.treatmentIds;
                }

                if (!string.IsNullOrEmpty(txtTreatmentCode.Text))
                {
                    filter.TREATMENT_ID = treatmentId;
                }
                else
                {
                    if (this.lstTreatmentID != null && this.lstTreatmentID.Count > 0)
                    {
                        filter.TREATMENT_IDs = this.lstTreatmentID;
                    }
                }

                if (cboType.EditValue != null)
                {
                    filter.DOCUMENT_TYPE_ID = (long)cboType.EditValue;
                }

                if (cboStatusPatientSign.EditValue != null && !string.IsNullOrEmpty(PatientCode))
                {
                    var sps = (PSType)cboStatusPatientSign.EditValue;
                    switch (sps)
                    {
                        case PSType.Unsigned:
                            filter.UNSIGNED = string.Format(lstPatientSignType.First().Description, PatientCode);
                            break;
                        case PSType.Signers:
                            filter.SIGNERS = string.Format(lstPatientSignType.First().Description, PatientCode);
                            break;
                        case PSType.PatientMustSign:
                            filter.UNSIGNED = string.Format(lstPatientSignType.First().Description, PatientCode);
                            var patientMustSignList = lstEmrType.Where(o => o.PATIENT_MUST_SIGN == 1).ToList();
                            filter.DOCUMENT_TYPE_IDs = patientMustSignList.Count > 0 ? patientMustSignList.Select(o => o.ID).ToList() : null;
                            break;
                        default:
                            break;
                    }
                }

                if (chkMergeDoc.Checked && !IsStatusDaHuy())
                {
                    filter.IS_DELETE = false;
                }
            }
            catch (Exception ex)
            {
                LogSystem.Error(ex);
            }
        }

        private void SetFilterNavBar(long treatmentId, ref EmrDocumentMergeViewFilter filter)
        {
            try
            {
                //filter.KEY_WORD = txtSearch.Text.Trim();
                if (cboStatus.EditValue == "Tất cả")
                {
                    filter.HAS_NEXT_SIGNER = null;
                    filter.HAS_REJECTER = null;
                }
                else if (cboStatus.EditValue == "Đã hoàn thành")
                {
                    filter.HAS_NEXT_SIGNER_OR_NOT_SIGNERS = false;
                    filter.HAS_REJECTER = false;
                }
                else if (cboStatus.EditValue == "Đang ký")
                {
                    filter.HAS_NEXT_SIGNER_OR_NOT_SIGNERS = true;
                    filter.HAS_REJECTER = false;
                }
                else if (cboStatus.EditValue == "Từ chối ký")
                {
                    filter.HAS_REJECTER = true;
                }

                if (!checkIncludeDelete.Checked)
                {
                    filter.IS_DELETE = false;
                }

                if (this.treatmentIds != null && this.treatmentIds.Count > 0)
                {
                    filter.TREATMENT_IDs = this.treatmentIds;
                }
                if (!chkSTORE_CODE.Checked)
                {
                    if (!string.IsNullOrEmpty(txtTreatmentCode.Text))
                    {
                        filter.TREATMENT_ID = treatmentId;
                    }
                    else
                    {
                        if (this.lstTreatmentID != null && this.lstTreatmentID.Count > 0)
                        {
                            filter.TREATMENT_IDs = this.lstTreatmentID;
                        }
                    }
                }

                if (cboType.EditValue != null)
                {
                    filter.DOCUMENT_TYPE_ID = (long)cboType.EditValue;
                }

                filter.IS_MERGE = chkMergeDoc.Checked;

                filter.IS_MERGE_NAME = chkMerge.Checked;
            }
            catch (Exception ex)
            {
                LogSystem.Error(ex);
            }
        }

        private void SetDefaultValue()
        {
            try
            {
                this.cboType.EditValue = null;
                this.btnFirst.Enabled = false;
                this.btnPrevious.Enabled = false;
                this.btnNext.Enabled = false;
                this.btnLast.Enabled = false;
                pictureEdit1.Image = imageCheck.Images[0];
                this.btnDelete.Enabled = false;
                this.btnPrint.Enabled = false;
                this.btnDownload.Enabled = false;
                this.btnPatientSign.Enabled = false;
                this.btnHomeRelativeSign.Enabled = false;
                this.txtTreatmentCode.Text = this.treatmentCode;
                if (!Config.ConfigKey.IsHasConnectionEmr)
                    return;
                EMR.Filter.EmrDocumentGroupFilter filter = new EmrDocumentGroupFilter();
                filter.IS_ACTIVE = IMSys.DbConfig.HIS_RS.COMMON.IS_ACTIVE__TRUE;
                this.currentDocumentGroups = new BackendAdapter(new CommonParam()).Get<List<EMR.EFMODEL.DataModels.EMR_DOCUMENT_GROUP>>(HIS.Desktop.Plugins.EmrDocument.EmrRequestUriStore.EMR_DOCUMENT_GROUP_GET, ApiConsumers.EmrConsumer, filter, null);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }
        #endregion

        private void btnSearch_Click(object sender, EventArgs e)
        {
            try
            {
                Inventec.Common.Logging.LogSystem.Debug("btnSearch_Click.1");
                FillDatagctFormList();
                Inventec.Common.Logging.LogSystem.Debug("btnSearch_Click.2");
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void LoadPdf(V_EMR_DOCUMENT data)
        {
            try
            {
                Inventec.Common.Logging.LogSystem.Debug(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => data.MERGE_CODE), data.MERGE_CODE) + "chkMergeDoc.Checked=" + chkMergeDoc.Checked);
                if ((chkMergeDoc.Checked || chkMerge.Checked) && !IsStatusDaHuy() && !String.IsNullOrEmpty(data.MERGE_CODE))
                {
                    LoadPdfMergeViewer(data);
                }
                else
                {
                    LoadPdfViewer(data);
                }

            }
            catch (Exception ex)
            {
                this.panel1.Controls.Clear();
                Inventec.Common.Logging.LogSystem.Error(ex);
                this.layoutControl1.Refresh();
            }
        }

        private void LoadPdfMergeViewer(V_EMR_DOCUMENT data)
        {
            try
            {
                //Van ban co khoa danh dau GOP NGANG -> lay van ban MOI NHAT da ky hoan tat cung MERGE_CODE
                if (IsMergeColumnDocument(data))
                {
                    LoadPdfMergeColumnViewer(data);
                    return;
                }

                outPdfFile = "";
                string strDTI = String.Format("{0}|{1}|{2}|{3}|{4}|{5}", ConfigSystems.URI_API_ACS, ConfigSystems.URI_API_EMR, ConfigSystems.URI_API_FSS, Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetTokenData().TokenCode, Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginName(), Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetUserName());
                DocumentManager documentManager = new DocumentManager(strDTI);

                //Tai file gop mot lan roi TU dung UC, de co the truyen DocumentCode cho thu vien:
                //GetUcDocumentMerge de trong DocumentCode nen UCViewer bo qua toan bo phan ve chu ky
                //benh nhan (chu ky chi nam o EMR_SIGN, khong nung vao file gop).
                //DOCUMENT_NAME chi truyen khi chkMerge duoc tich - giu dung hanh vi cu (gop theo ten).
                V_EMR_DOCUMENT dataMerge = new V_EMR_DOCUMENT();
                dataMerge.MERGE_CODE = data.MERGE_CODE;
                dataMerge.TREATMENT_CODE = data.TREATMENT_CODE;
                dataMerge.ORIGINAL_HIGH = data.ORIGINAL_HIGH;
                dataMerge.DOCUMENT_NAME = chkMerge.Checked ? data.DOCUMENT_NAME : null;
                documentManager.GetFileDocumentMergeWithUri(dataMerge, null, ref outPdfFile);
                Inventec.Common.Logging.LogSystem.Info("LoadPdfMergeViewer: file gop=" + outPdfFile + ", DOCUMENT_CODE=" + data.DOCUMENT_CODE + ", MERGE_CODE=" + data.MERGE_CODE);

                System.Windows.Forms.UserControl uc = null;
                if (!String.IsNullOrEmpty(outPdfFile) && File.Exists(outPdfFile))
                {
                    uc = BuildMergeViewerWithPatientSign(data, outPdfFile);
                }
                if (uc == null)
                {
                    //Khong dung duoc khung xem kem chu ky => quay ve dung duong cu
                    Inventec.Common.Logging.LogSystem.Warn("LoadPdfMergeViewer: dung lai GetUcDocumentMerge (khung xem gop mac dinh)");
                    uc = documentManager.GetUcDocumentMerge(data, ref outPdfFile, chkMerge.Checked);
                }

                if (uc != null)
                {
                    uc.Dock = DockStyle.Fill;
                    this.panel1.Controls.Clear();
                    this.panel1.Controls.Add(uc);

                    string message = "Xem văn bản gộp. Mã văn bản: " + data.DOCUMENT_CODE + ", MERGE_CODE:" + data.MERGE_CODE + ", TREATMENT_CODE: " + data.TREATMENT_CODE + ". Thời gian xem: " + Inventec.Common.DateTime.Convert.SystemDateTimeToTimeSeparateString(DateTime.Now) + ". Người xem: " + Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginName();
                    His.EventLog.Logger.Log(GlobalVariables.APPLICATION_CODE, Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginName(), message, Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginAddress());

                    Inventec.Common.Logging.LogSystem.Debug(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => message), message));
                }
                else
                {
                    this.panel1.Controls.Clear();
                }
            }
            catch (Exception ex)
            {
                this.panel1.Controls.Clear();
                this.panel1 = new Panel();
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        /// <summary>
        /// Dong chu ky benh nhan len ban gop roi tra ve UC de hien thi.
        /// Ban gop tu api/EmrDocument/MakeDocumentMergeBySdo khong chua chu ky benh nhan vi chu ky
        /// ky bang signpad/van tay chi duoc luu o EMR_SIGN (SIGN_IMAGE + toa do), khong nung vao file.
        /// Dung lai dung cach nut In dang lam: ProcessInsertPatientSign theo van ban dai dien.
        /// Tra null khi khong co chu ky hoac dong that bai => goi ham giu nguyen UC cu.
        /// </summary>
        private System.Windows.Forms.UserControl BuildMergeViewerWithPatientSign(V_EMR_DOCUMENT data, string mergeFile)
        {
            try
            {
                if (data == null || String.IsNullOrEmpty(mergeFile) || !File.Exists(mergeFile))
                    return null;

                CommonParam paramCommon = new CommonParam();

                //Chu ky co the nam o phieu khac trong cung nhom gop, khong han la dong dai dien
                //=> lay danh sach van ban cua nhom theo MERGE_CODE de do.
                List<V_EMR_DOCUMENT> documentsInGroup = null;
                if (!String.IsNullOrEmpty(data.MERGE_CODE))
                {
                    EmrDocumentViewFilter documentFilter = new EmrDocumentViewFilter();
                    documentFilter.MERGE_CODE__EXACT = data.MERGE_CODE;
                    documentFilter.TREATMENT_ID = data.TREATMENT_ID;
                    documentFilter.IS_DELETE = false;
                    documentFilter.ORDER_FIELD = "DOCUMENT_TIME";
                    documentFilter.ORDER_DIRECTION = "ASC";
                    documentsInGroup = new BackendAdapter(paramCommon).Get<List<V_EMR_DOCUMENT>>(
                        HIS.Desktop.Plugins.EmrDocument.EmrRequestUriStore.EMR_DOCUMENT_GET_VIEW, ApiConsumers.EmrConsumer, documentFilter, paramCommon);
                }
                List<long> documentIdsInGroup = (documentsInGroup != null && documentsInGroup.Count > 0)
                    ? documentsInGroup.Select(o => o.ID).ToList()
                    : new List<long>() { data.ID };
                if (!documentIdsInGroup.Contains(data.ID)) documentIdsInGroup.Add(data.ID);

                EmrSignViewFilter signFilter = new EmrSignViewFilter();
                signFilter.PATIENT_CODE__EXACT = data.PATIENT_CODE;
                List<EMR_SIGN> apiResultEmrSign = new BackendAdapter(paramCommon).Get<List<EMR_SIGN>>("api/EmrSign/Get", ApiConsumers.EmrConsumer, signFilter, paramCommon);
                List<EMR_SIGN> signsInGroup = (apiResultEmrSign != null)
                    ? apiResultEmrSign.Where(o => documentIdsInGroup.Contains(o.DOCUMENT_ID)
                            && o.IS_SIGN_ELECTRONIC == 1
                            && o.COOR_X_RECTANGLE > 0
                            && o.COOR_Y_RECTANGLE > 0).ToList()
                    : new List<EMR_SIGN>();

                Inventec.Common.Logging.LogSystem.Info(String.Format(
                    "BuildMergeViewerWithPatientSign: MERGE_CODE={0}, so van ban trong nhom={1}, so dong ky hop le trong nhom={2}, dong dai dien ID={3} co {4} dong ky",
                    data.MERGE_CODE, documentIdsInGroup.Count, signsInGroup.Count, data.ID,
                    signsInGroup.Count(o => o.DOCUMENT_ID == data.ID)));

                //Khong co chu ky thi de trong DocumentCode => khung xem y nhu ban gop cu
                string documentCodeSign = "";
                if (signsInGroup.Count == 0)
                {
                    Inventec.Common.Logging.LogSystem.Info("BuildMergeViewerWithPatientSign: khong co chu ky benh nhan trong nhom. DOCUMENT_CODE=" + data.DOCUMENT_CODE);
                }
                else
                {
                    //Uu tien dong dai dien; khong co thi lay van ban moi nhat trong nhom co chu ky
                    long documentIdSign = signsInGroup.Any(o => o.DOCUMENT_ID == data.ID)
                        ? data.ID
                        : signsInGroup.OrderByDescending(o => o.DOCUMENT_ID).First().DOCUMENT_ID;
                    documentCodeSign = data.DOCUMENT_CODE;
                    if (documentIdSign != data.ID)
                    {
                        var documentSign = (documentsInGroup != null) ? documentsInGroup.FirstOrDefault(o => o.ID == documentIdSign) : null;
                        documentCodeSign = (documentSign != null) ? documentSign.DOCUMENT_CODE : "";
                        Inventec.Common.Logging.LogSystem.Info(String.Format(
                            "BuildMergeViewerWithPatientSign: dong dai dien khong co chu ky => lay chu ky cua van ban DOCUMENT_ID={0}, DOCUMENT_CODE={1}", documentIdSign, documentCodeSign));
                    }
                }

                //KHONG tu ve chu ky o plugin: ProcessInsertPatientSign cua plugin dung DisplayConfig rieng
                //nen ra khac ca kich thuoc anh va cau chu so voi khi xem tung van ban.
                //Chi can truyen DocumentCode vao InputADO: UCViewer se tu lay EMR_SIGN + V_EMR_DOCUMENT
                //roi ve bang WaterMarkProcess.ProcessInsertWaterMark - dung bo logic cua luong xem 1 van ban.
                //GetUcDocumentMerge de trong DocumentCode nen thu vien bo qua toan bo phan ve chu ky.
                //Dung GenerateInputADO nhu cac khung xem khac cua plugin (co DTI, MediOrgCode...)
                //roi ep lai cac co cho dung ban gop: chi xem, chi noi dung, khong ky.
                SignLibraryGUIProcessor libraryProcessor = new SignLibraryGUIProcessor();
                InputADO inputADO = new EmrGenerateProcessor().GenerateInputADO(data.TREATMENT_CODE, documentCodeSign, data.DOCUMENT_NAME, currentModule.RoomId);
                inputADO.DocumentTypeCode = "";
                inputADO.HisCode = "";
                inputADO.IsSign = false;
                inputADO.IsSave = false;
                inputADO.IsExport = false;
                inputADO.IsShowPatientSign = false;
                inputADO.IsPrint = true;
                inputADO.IsPrintOnlyContent = true;
                inputADO.IsSignConfig = false;
                if (!String.IsNullOrEmpty(data.PAPER_NAME) && data.RAW_KIND.HasValue && data.WIDTH.HasValue && data.HEIGHT.HasValue)
                {
                    inputADO.PaperSizeDefault = new System.Drawing.Printing.PaperSize(data.PAPER_NAME, (int)data.WIDTH, (int)data.HEIGHT);
                    inputADO.PaperSizeDefault.RawKind = data.RAW_KIND.Value;
                }

                //Dung overload theo FILE - dung duong ma DocumentManager.GetUcDocumentMerge di.
                //Overload base64 chay ValidParam(..., true, ...) nen co the lay ban da ky tren server
                //hien thi thay cho file gop => ra bo cuc khac hoan toan.
                return libraryProcessor.GetUC(mergeFile, inputADO);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
                return null;
            }
        }

        /// <summary>Khung xem van ban gop NGANG theo MERGE_CODE (moi van ban mot cot).</summary>
        private void LoadPdfMergeColumnViewer(V_EMR_DOCUMENT data)
        {
            try
            {
                string warning, error;
                byte[] merged = BuildMergeColumnPdfByMergeCode(data, out warning, out error);
                if (merged == null)
                {
                    this.panel1.Controls.Clear();
                    if (!String.IsNullOrWhiteSpace(error))
                        DevExpress.XtraEditors.XtraMessageBox.Show(error, Resources.ResourceMessage.ThongBao, System.Windows.Forms.MessageBoxButtons.OK);
                    return;
                }

                SignLibraryGUIProcessor libraryProcessor = new SignLibraryGUIProcessor();
                Inventec.Common.SignLibrary.ADO.InputADO inputADO = new EmrGenerateProcessor().GenerateInputADO(data.TREATMENT_CODE, data.DOCUMENT_CODE, data.DOCUMENT_NAME, currentModule.RoomId);
                inputADO.IsSign = false;
                inputADO.IsSave = false;
                inputADO.IsExport = false;
                inputADO.IsPrint = true;
                inputADO.IsEnableButtonPrint = controlAcs != null && controlAcs.FirstOrDefault(o => o.CONTROL_CODE == "EMR000002") != null;
                inputADO.IsShowPatientSign = false;
                inputADO.IsSignConfig = false;
                if (data.WIDTH != null && data.HEIGHT != null && data.RAW_KIND != null)
                {
                    inputADO.PaperSizeDefault = new System.Drawing.Printing.PaperSize(data.PAPER_NAME, (int)data.WIDTH, (int)data.HEIGHT);
                    inputADO.PaperSizeDefault.RawKind = (int)data.RAW_KIND;
                }

                var uc = libraryProcessor.GetUC(Convert.ToBase64String(merged), FileType.Pdf, inputADO);
                if (uc != null)
                {
                    uc.Dock = DockStyle.Fill;
                    this.panel1.Controls.Clear();
                    this.panel1.Controls.Add(uc);

                    string message = "Xem văn bản gộp ngang. Mã văn bản: " + data.DOCUMENT_CODE + ", MERGE_CODE:" + data.MERGE_CODE + ", TREATMENT_CODE: " + data.TREATMENT_CODE + ". Thời gian xem: " + Inventec.Common.DateTime.Convert.SystemDateTimeToTimeSeparateString(DateTime.Now) + ". Người xem: " + Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginName();
                    His.EventLog.Logger.Log(GlobalVariables.APPLICATION_CODE, Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginName(), message, Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginAddress());
                }
                else
                {
                    this.panel1.Controls.Clear();
                }

                if (!String.IsNullOrWhiteSpace(warning))
                    DevExpress.XtraEditors.XtraMessageBox.Show(warning, Resources.ResourceMessage.ThongBao, System.Windows.Forms.MessageBoxButtons.OK);
            }
            catch (Exception ex)
            {
                this.panel1.Controls.Clear();
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        /// <summary>
        /// Tài khoản đang đăng nhập có trong danh sách người ký EMR (EMR_SIGNER) không. Hỏi máy chủ EMR một lần cho mỗi lần mở màn.
        /// Gọi API lỗi (không xác định được) => coi như là người ký để giữ nguyên hành vi cũ (vCong 63522).
        /// </summary>
        private bool IsCurrentLoginEmrSigner()
        {
            if (this.isCurrentLoginEmrSigner.HasValue)
                return this.isCurrentLoginEmrSigner.Value;

            bool result = true;
            try
            {
                string loginName = Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginName();
                if (String.IsNullOrWhiteSpace(loginName))
                    return result;

                CommonParam param = new CommonParam();
                EMR.Filter.EmrSignerFilter filter = new EMR.Filter.EmrSignerFilter();
                filter.LOGINNAMEs = new List<string>() { loginName, loginName.ToLower(), loginName.ToUpper() };
                var signers = new BackendAdapter(param).Get<List<EMR.EFMODEL.DataModels.EMR_SIGNER>>("api/EmrSigner/Get", ApiConsumers.EmrConsumer, filter, param);
                if (signers != null && signers.Count > 0)
                {
                    this.isCurrentLoginEmrSigner = true;
                }
                else if (!param.HasException && (param.Messages == null || param.Messages.Count == 0) && (param.BugCodes == null || param.BugCodes.Count == 0))
                {
                    this.isCurrentLoginEmrSigner = false;
                }
                else
                {
                    Inventec.Common.Logging.LogSystem.Warn("IsCurrentLoginEmrSigner: goi EmrSigner/Get loi, giu hanh vi cu (coi la nguoi ky)." + Inventec.Common.Logging.LogUtil.TraceData("param", param));
                }
                result = this.isCurrentLoginEmrSigner ?? true;
                Inventec.Common.Logging.LogSystem.Info("IsCurrentLoginEmrSigner: loginName=" + loginName + ", result=" + result);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
                result = true;
            }
            return result;
        }

        private void LoadPdfViewer(V_EMR_DOCUMENT data)
        {
            try
            {
                SignLibraryGUIProcessor libraryProcessor = new SignLibraryGUIProcessor();
                Inventec.Common.SignLibrary.ADO.InputADO inputADO = new EmrGenerateProcessor().GenerateInputADO(data.TREATMENT_CODE, data.DOCUMENT_CODE, data.DOCUMENT_NAME, currentModule.RoomId);
                this.IsSigning = data.REJECTER == null;
                bool isNextSignerIsCurrentLogin = this.IsSigning
                    && data.NEXT_SIGNER == Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginName();
                bool isWaitingPatientSign = ((data.NEXT_SIGNER == null && (data.SIGNERS == null || !data.SIGNERS.Contains("#@!@#" + data.PATIENT_CODE))) || (data.NEXT_SIGNER != null && data.NEXT_SIGNER.Contains("#@!@#" + data.PATIENT_CODE)))
                            && Config.ConfigKey.patientSignOption == "3";
                //EMR.EMR_DOCUMENT.PATIENT_SIGN.OPTION = 3 bat che do ky cho moi van ban chua co chu ky benh nhan.
                //Thu vien ky o che do ky bat buoc tai khoan phai la nguoi ky EMR: tai khoan chi xem/in (khong co trong EMR_SIGNER)
                //bi bao "Xu ly that bai" + hoi dang nhap tai khoan khac roi khong hien van ban => chi bat ky khi tai khoan la nguoi ky (vCong 63522).
                if (!isNextSignerIsCurrentLogin && isWaitingPatientSign && !IsCurrentLoginEmrSigner())
                {
                    Inventec.Common.Logging.LogSystem.Info("LoadPdfViewer: tai khoan dang nhap khong co trong EMR_SIGNER => mo xem van ban o che do chi xem (khong ky). DOCUMENT_CODE=" + data.DOCUMENT_CODE);
                    isWaitingPatientSign = false;
                }
                inputADO.IsSign = isNextSignerIsCurrentLogin || isWaitingPatientSign;

                inputADO.IsSave = false;
                inputADO.IsExport = false;
                inputADO.IsPrint = true;
                inputADO.IsEnableButtonPrint = controlAcs != null && controlAcs.FirstOrDefault(o => o.CONTROL_CODE == "EMR000002") != null;
                inputADO.IsShowPatientSign = true;

                if (data.WIDTH != null && data.HEIGHT != null && data.RAW_KIND != null)
                {
                    inputADO.PaperSizeDefault = new System.Drawing.Printing.PaperSize(data.PAPER_NAME, (int)data.WIDTH, (int)data.HEIGHT);
                    if (data.RAW_KIND != null)
                    {
                        inputADO.PaperSizeDefault.RawKind = (int)data.RAW_KIND;
                    }
                }
                Inventec.Common.Logging.LogSystem.Debug(Inventec.Common.Logging.LogUtil.TraceData("inputADO______", inputADO));

                Inventec.Common.Logging.LogSystem.Info("data.LAST_VERSION_URL: " + data.LAST_VERSION_URL);
                if (!String.IsNullOrEmpty(data.LAST_VERSION_URL))
                {
                    //int opt = 0; int.TryParse(Config.ConfigKey.PrintUsingWatermark, out opt);
                    //bool showWatermark = (opt == 1 || opt == 2);
                    var documentFileSDOs = GetEmrDocumentFile(data, null, null, null, null);
                    var uc = libraryProcessor.GetUC(documentFileSDOs != null && documentFileSDOs.Count > 0 ? documentFileSDOs[0].Base64Data : null, FileType.Pdf, inputADO);
                    if (uc != null)
                    {
                        uc.Dock = DockStyle.Fill;
                        this.panel1.Controls.Clear();
                        this.panel1.Controls.Add(uc);

                        string message = "Xem văn bản. Mã văn bản: " + data.DOCUMENT_CODE + ", TREATMENT_CODE: " + data.TREATMENT_CODE + ". Thời gian xem: " + Inventec.Common.DateTime.Convert.SystemDateTimeToTimeSeparateString(DateTime.Now) + ". Người xem: " + Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginName();
                        His.EventLog.Logger.Log(GlobalVariables.APPLICATION_CODE, Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginName(), message, Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginAddress());
                    }
                    else
                    {
                        this.panel1.Controls.Clear();
                    }
                }
                else
                {
                    this.panel1.Controls.Clear();
                }
            }
            catch (Exception ex)
            {
                this.panel1.Controls.Clear();
                this.panel1 = new Panel();
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private List<EmrDocumentFileSDO> GetEmrDocumentFile(V_EMR_DOCUMENT document, List<long> docIds, bool? IsMerge, bool? IsShowPatientSign, bool? IsShowWatermark)
        {
            CommonParam paramCommon = new CommonParam();
            EmrDocumentDownloadFileSDO sdo = new EmrDocumentDownloadFileSDO();
            var emrFilter = new EMR.Filter.EmrDocumentViewFilter();
            if (document != null)
                emrFilter.ID = document.ID;
            else
                emrFilter.IDs = docIds;
            sdo.EmrDocumentViewFilter = emrFilter;
            sdo.IsMerge = IsMerge;
            sdo.IsShowPatientSign = IsShowPatientSign;
            sdo.IsShowWatermark = IsShowWatermark;
            int opt = 0;
            int.TryParse(Config.ConfigKey.PrintUsingWatermark, out opt);
            sdo.IsView = (opt == 1 || opt == 2);
            sdo.RoomCode = room != null ? room.ROOM_CODE : null;
            sdo.DepartmentCode = room != null ? room.DEPARTMENT_CODE : null;
            sdo.IsRoomLT = room != null ? room.ROOM_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_ROOM_TYPE.ID__LT : false;
            listNumOrderDocument.Clear();
            CreateNumOrderDocuments();
            sdo.NumOrderDocuments = listNumOrderDocument.Select(x => new EMR.SDO.NumOrderDocumentSDO
            {
                IdDocument = x.IdDocument,
                STT = x.STT,
            }).ToList();
            Inventec.Common.Logging.LogSystem.Debug(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => sdo), sdo));

            // Check config to determine download source
            int downloadOption = 0;
            int.TryParse(Config.ConfigKey.DownloadFileOption, out downloadOption);

            if (downloadOption == 1)
            {
                // Download from FSS
                return GetEmrDocumentFileFromFSS(document, docIds, IsMerge, IsShowPatientSign, IsShowWatermark);
            }
            else
            {
                // Download from EMR BE (existing behavior)
                return new BackendAdapter(paramCommon).Post<List<EmrDocumentFileSDO>>("api/EmrDocument/DownloadFile", ApiConsumers.EmrConsumer, sdo, paramCommon);
            }
        }


        private List<EmrDocumentFileSDO> GetEmrDocumentFileFromFSS(V_EMR_DOCUMENT document, List<long> docIds, bool? IsMerge, bool? IsShowPatientSign, bool? IsShowWatermark)
        {
            Dictionary<long, string> FileJoin = new Dictionary<long, string>();
            List<EmrDocumentFileSDO> result = new List<EmrDocumentFileSDO>();
            try
            {
                CommonParam paramCommon = new CommonParam();
                List<V_EMR_DOCUMENT> documents = new List<V_EMR_DOCUMENT>();

                // Get document info
                if (document != null)
                {
                    documents.Add(document);
                }
                else if (docIds != null && docIds.Count > 0)
                {
                    EmrDocumentViewFilter filter = new EmrDocumentViewFilter();
                    filter.IDs = docIds;
                    documents = new BackendAdapter(paramCommon).Get<List<V_EMR_DOCUMENT>>("api/EmrDocument/GetView", ApiConsumers.EmrConsumer, filter, paramCommon);
                }
                if (documents == null || documents.Count == 0)
                {
                    Inventec.Common.Logging.LogSystem.Warn("GetEmrDocumentFileFromFSS: No documents found");
                    return result;
                }
                // Sort đúng thứ tự giao diện
                var orderedDocs = documents
                    .OrderBy(d => listNumOrderDocument.FindIndex(o => o.IdDocument == d.ID))
                    .ToList();

                // Lay tat ca sign: ve vao TUNG van ban truoc, sau do moi ghep (neu tick gop) => tick gop van co van tay.
                // Truoc day bo qua khi IsMerge => tai van ban gop mat chu ky benh nhan.
                List<EMR_SIGN> allSigns = new List<EMR_SIGN>();
                bool needInsertSign = (IsShowPatientSign == true);
                if (needInsertSign)
                {
                    EmrSignViewFilter signFilter = new EmrSignViewFilter();
                    signFilter.DOCUMENT_IDs = documents.Select(d => d.ID).ToList();
                    allSigns = new BackendAdapter(paramCommon).Get<List<EMR_SIGN>>("api/EmrSign/Get", ApiConsumers.EmrConsumer, signFilter, paramCommon) ?? new List<EMR_SIGN>();
                }
                foreach (var doc in orderedDocs)
                {
                    if (string.IsNullOrEmpty(doc.LAST_VERSION_URL)) continue;
                    Inventec.Common.Logging.LogSystem.Debug("Tải file từ FSS: " + Inventec.Common.Logging.LogUtil.TraceData("LAST_VERSION_URL:", doc.LAST_VERSION_URL));
                    using (MemoryStream rawStream = Inventec.Fss.Client.FileDownload.GetFile(doc.LAST_VERSION_URL))
                    {

                        if (rawStream == null || rawStream.Length == 0) continue;


                        rawStream.Position = 0;

                        MemoryStream finalStream = rawStream;
                        string convertTpPdf = Utils.GenerateTempFileWithin();
                        Stream sourceStreamCopy = new MemoryStream();
                        sourceStreamCopy = new MemoryStream();
                        finalStream.CopyTo(sourceStreamCopy);
                        finalStream.Position = 0;
                        if (!doc.LAST_VERSION_URL.EndsWith("pdf"))
                        {
                            var reader1 = new iTextSharp.text.pdf.PdfReader(finalStream);
                            int pageCount = reader1.NumberOfPages;
                            iTextSharp.text.Rectangle pageSize = reader1.GetPageSizeWithRotation(reader1.NumberOfPages);
                            iTextSharp.text.Rectangle pageSize1 = new iTextSharp.text.Rectangle(pageSize.Left, pageSize.Bottom, pageSize.Right, (pageSize.Bottom + pageSize.Height), pageSize.Rotation);
                            Stream streamConvert = new FileStream(convertTpPdf, FileMode.Create, FileAccess.Write);
                            iTextSharp.text.Document iTextdocument = new iTextSharp.text.Document(pageSize1, 0, 0, 0, 0);
                            iTextSharp.text.pdf.PdfWriter writer = iTextSharp.text.pdf.PdfWriter.GetInstance(iTextdocument, streamConvert);
                            iTextdocument.Open();
                            writer.Open();

                            iTextSharp.text.Image img = iTextSharp.text.Image.GetInstance(finalStream);
                            if (img.Height > img.Width)
                            {
                                float percentage = 0.0f;
                                percentage = pageSize.Height / img.Height;
                                img.ScalePercent(percentage * 100);
                            }
                            else
                            {
                                float percentage = 0.0f;
                                percentage = pageSize.Width / img.Width;
                                img.ScalePercent(percentage * 100);
                            }
                            iTextdocument.Add(img);
                            iTextdocument.Close();
                            writer.Close();
                            try
                            {
                                reader1.Close();
                            }
                            catch { }

                            string tempFilePath = Utils.GenerateTempFileWithin();
                            //string base64 = Convert.ToBase64String(finalStream.ToArray());
                            if (IsShowWatermark == true)
                            {
                                WaterMarkProcess.ProcessInsertWaterMark(convertTpPdf, tempFilePath, document);
                                finalStream = new MemoryStream(File.ReadAllBytes(tempFilePath));
                            }

                            string base64 = Convert.ToBase64String(finalStream.ToArray());
                            result.Add(new EmrDocumentFileSDO
                            {
                                DocumentId = doc.ID,
                                DocumentName = doc.DOCUMENT_NAME,
                                Extension = "pdf",
                                Base64Data = base64
                            });

                            if (!string.IsNullOrEmpty(tempFilePath) && File.Exists(tempFilePath))
                            {
                                try { File.Delete(tempFilePath); } catch { }
                            }
                            FileJoin.Add(doc.ID, convertTpPdf);
                        }
                        else
                        {

                            string tempFilePath = Utils.GenerateTempFileWithin();

                            if (needInsertSign)
                            {
                                var docPatientSigns = allSigns
                                    .Where(s => s.DOCUMENT_ID == doc.ID
                                        && s.IS_SIGN_ELECTRONIC == 1
                                        && s.COOR_X_RECTANGLE > 0
                                        && s.COOR_Y_RECTANGLE > 0)
                                    .ToList();

                                LogSystem.Info(string.Format(
                                    "[FingerPrintSize][EmrDocument][GetFileSDO] Pre-filter tai GetFileSDO: documentId={0}, tong dong ky cua tai lieu={1}, sau loc (X>0, Y>0, IS_SIGN_ELECTRONIC=1) con {2}",
                                    doc.ID,
                                    (allSigns == null ? 0 : allSigns.Where(s => s.DOCUMENT_ID == doc.ID).Count()),
                                    docPatientSigns.Count));

                                if (docPatientSigns.Count > 0)
                                {
                                    using (FileStream fs = new FileStream(tempFilePath, FileMode.Create))
                                    {
                                        rawStream.CopyTo(fs);
                                    }

                                    PdfReader reader = new PdfReader(File.ReadAllBytes(tempFilePath));
                                    ProcessInsertPatientSign(reader, tempFilePath, doc.ID, docPatientSigns, "GetFileSDO");
                                    reader.Close();

                                    finalStream = new MemoryStream(File.ReadAllBytes(tempFilePath));
                                }
                            }
                            string pdfAddFile = Utils.GenerateTempFileWithin();
                            Utils.ByteToFile(Utils.StreamToByte(finalStream), pdfAddFile);
                            if (IsShowWatermark == true)
                            {
                                WaterMarkProcess.ProcessInsertWaterMark(tempFilePath, pdfAddFile, document);
                                finalStream = new MemoryStream(File.ReadAllBytes(pdfAddFile));
                            }
                            string base64 = Convert.ToBase64String(finalStream.ToArray());

                            result.Add(new EmrDocumentFileSDO
                            {
                                DocumentId = doc.ID,
                                DocumentName = doc.DOCUMENT_NAME,
                                Extension = "pdf",
                                Base64Data = base64
                            });

                            if (!string.IsNullOrEmpty(tempFilePath) && File.Exists(tempFilePath))
                            {
                                try { File.Delete(tempFilePath); } catch { }
                            }
                            FileJoin.Add(doc.ID, pdfAddFile);
                        }


                        try
                        {
                            if (finalStream != null)
                                finalStream.Close();
                        }
                        catch { }
                    }
                }

                // Merge chỉ khi IsMerge và không chèn sign
                if (IsMerge == true && FileJoin.Count > 1 && document == null)
                {
                    string desFileJoined = Utils.GenerateTempFileWithin();
                    var elementFirst = FileJoin.FirstOrDefault();
                    FileJoin.Remove(elementFirst.Key);
                    InsertPage1Optimized(null, elementFirst.Value, FileJoin, desFileJoined, null, 0, false);
                    byte[] pdfBytes = File.ReadAllBytes(desFileJoined);

                    string mergedBase64 = Convert.ToBase64String(pdfBytes);
                    result = new List<EmrDocumentFileSDO>
                    {
                        new EmrDocumentFileSDO
                        {
                            DocumentId = 99999,
                            DocumentName = "Merged_Document",
                            Extension = "pdf",
                            Base64Data = mergedBase64
                        }
                    };
                    if (!string.IsNullOrEmpty(desFileJoined) && File.Exists(desFileJoined))
                    {
                        try { File.Delete(desFileJoined); } catch { }
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            finally
            {
                foreach (var file in FileJoin.Values)
                {
                    try { if (File.Exists(file)) File.Delete(file); } catch { }

                }
            }

            return result;
        }

        public string ConvertToBase64(Stream stream)
        {
            byte[] bytes;
            using (var memoryStream = new MemoryStream())
            {
                stream.CopyTo(memoryStream);
                bytes = memoryStream.ToArray();
            }

            string base64 = Convert.ToBase64String(bytes);
            return base64;
        }

        private static List<EmrDocumentFileSDO> MergePdfDocumentsNoSign(List<string> documents)
        {
            try
            {
                MemoryStream mergedStream = new MemoryStream();

                string desFileJoined = Utils.GenerateTempFileWithin();

                Stream currentStream = File.Open(desFileJoined, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite);
                var pdfConcat = new iTextSharp.text.pdf.PdfConcatenate(currentStream);

                var pages = new List<int>();
                foreach (var file in documents)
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
                currentStream.Close();

                byte[] pdfBytes = File.ReadAllBytes(desFileJoined);

                string mergedBase64 = Convert.ToBase64String(pdfBytes);

                try
                {
                    pdfConcat.Close();
                }
                catch { }
                return new List<EmrDocumentFileSDO>
                    {
                        new EmrDocumentFileSDO
                        {
                            DocumentId = 99999,
                            DocumentName = "Merged_Document",
                            Extension = "pdf",
                            Base64Data = mergedBase64
                        }
                    };
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
                return null;
            }
        }

        private List<EmrDocumentFileSDO> MergePdfDocuments_OLD(List<EmrDocumentFileSDO> documents)
        {
            try
            {
                List<string> tempFiles = new List<string>();

                foreach (var doc in documents)
                {
                    if (doc.Extension.ToLower().Equals("pdf"))
                    {
                        string tempFile = Utils.GenerateTempFileWithin();
                        Utils.ByteToFile(Utils.StreamToByte(new MemoryStream(Convert.FromBase64String(doc.Base64Data))), tempFile);
                        tempFiles.Add(tempFile);
                    }
                }

                if (tempFiles.Count > 0)
                {
                    string outputFile = Utils.GenerateTempFileWithin();
                    Stream outputStream = File.Open(outputFile, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite);
                    var pdfConcat = new iTextSharp.text.pdf.PdfConcatenate(outputStream);

                    foreach (var file in tempFiles)
                    {
                        iTextSharp.text.pdf.PdfReader pdfReader = new iTextSharp.text.pdf.PdfReader(file);
                        List<int> pages = new List<int>();
                        for (int i = 0; i <= pdfReader.NumberOfPages; i++)
                        {
                            pages.Add(i);
                        }
                        pdfReader.SelectPages(pages);
                        pdfConcat.AddPages(pdfReader);
                        pdfReader.Close();
                    }

                    pdfConcat.Close();
                    outputStream.Close();

                    // Read merged file
                    byte[] mergedData = File.ReadAllBytes(outputFile);
                    string mergedBase64 = Convert.ToBase64String(mergedData);

                    foreach (var file in tempFiles)
                    {
                        try { if (File.Exists(file)) File.Delete(file); } catch { }
                    }
                    try { if (File.Exists(outputFile)) File.Delete(outputFile); } catch { }

                    EmrDocumentFileSDO mergedDoc = new EmrDocumentFileSDO();
                    mergedDoc.DocumentId = documents.First().DocumentId;
                    mergedDoc.DocumentName = "Merged_Document";
                    mergedDoc.Extension = "pdf";
                    mergedDoc.Base64Data = mergedBase64;

                    return new List<EmrDocumentFileSDO> { mergedDoc };
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }

            return documents;
        }

        private bool CanDeleteDocument(EmrDocumentADO doc)
        {
            try
            {
                string configValue = Config.ConfigKey.DoNotAllowDeletingIfExistServiceReq;
                if (configValue != "1") return true;

                if (string.IsNullOrEmpty(doc.SIGNERS) || string.IsNullOrEmpty(doc.HIS_CODE)) return true;

                string pattern = "SERVICE_REQ_CODE:";
                int idx = doc.HIS_CODE.IndexOf(pattern, StringComparison.OrdinalIgnoreCase);
                if (idx < 0) return true;

                int start = idx + pattern.Length;

                if (doc.HIS_CODE.Length < start + 12)
                {
                    return true;
                }

                string serviceReqCode = doc.HIS_CODE.Substring(start, 12);

                // (Tùy chọn) chỉ giữ chữ số nếu muốn
                serviceReqCode = new string(serviceReqCode.Where(char.IsDigit).ToArray());

                if (string.IsNullOrEmpty(serviceReqCode)) return true;

                // Gọi API kiểm tra y lệnh
                var filter = new MOS.Filter.HisServiceReqViewFilter();
                filter.SERVICE_REQ_CODE = serviceReqCode;

                var serviceReqs = new BackendAdapter(new CommonParam()).Get<List<MOS.EFMODEL.DataModels.V_HIS_SERVICE_REQ>>(
                    "api/HisServiceReq/GetView", ApiConsumers.MosConsumer, filter, null);

                bool isServiceResult = doc.DOCUMENT_TYPE_ID == IMSys.DbConfig.EMR_RS.EMR_DOCUMENT_TYPE.ID__SERVICE_RESULT;

                // Cho xóa nếu không có y lệnh hoặc là văn bản kết quả
                if (serviceReqs == null || serviceReqs.Count == 0 || isServiceResult) return true;

                // Nếu có y lệnh và chưa bị xóa thì chặn
                var existReq = serviceReqs.FirstOrDefault(x => x.IS_DELETE != 1);
                if (existReq != null)
                {
                    MessageBox.Show(
                        string.Format("Văn bản được gắn với y lệnh {0}. Vui lòng xóa y lệnh trước!", serviceReqCode),
                        "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
                // An toàn: nếu lỗi khi kiểm tra thì không cho xóa
                return false;
            }
        }


        private void repositoryItem__Delete_E_ButtonClick(object sender, DevExpress.XtraEditors.Controls.ButtonPressedEventArgs e)
        {
            try
            {
                if (MessageBox.Show(
                    LibraryMessage.MessageUtil.GetMessage(LibraryMessage.Message.Enum.HeThongTBCuaSoThongBaoBanCoMuonHuyDuLieuKhong),
                    "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                {
                    return;
                }

                var rowData = treeListDocument.GetDataRecordByNode(treeListDocument.FocusedNode) as EmrDocumentADO;
                if (rowData == null) return;

                // Gọi validate
                if (!CanDeleteDocument(rowData)) return;

                // Nếu pass validate thì gọi API xóa
                CommonParam param = new CommonParam();
                var resultData = new BackendAdapter(param).Post<bool>(
                    EMR.URI.EmrDocument.DELETE, ApiConsumers.EmrConsumer, rowData.ID, param);

                if (resultData)
                {
                    this.documentUpdateStateForIntegrateSystem.UpdateStateIGSys(rowData, SignStateCode.DOCUMENT_DELETE);
                    FillDatagctFormList();
                }

                #region Hien thi message thong bao
                MessageManager.Show(this, param, resultData);
                #endregion
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }


        private void repositoryItem__SetingSign_E_ButtonClick(object sender, DevExpress.XtraEditors.Controls.ButtonPressedEventArgs e)
        {
            try
            {
                var rowData = treeListDocument.GetDataRecordByNode(treeListDocument.FocusedNode) as EmrDocumentADO;
                List<object> listArgs = new List<object>();
                listArgs.Add(rowData.ID);
                HIS.Desktop.ModuleExt.PluginInstanceBehavior.ShowModule("EMR.Desktop.Plugins.EmrSign", this.currentModule.RoomId, this.currentModule.RoomTypeId, listArgs);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void repositoryItembtnAttack_ButtonClick(object sender, ButtonPressedEventArgs e)
        {
            try
            {
                var rowData = treeListDocument.GetDataRecordByNode(treeListDocument.FocusedNode) as EmrDocumentADO;
                frmAttackFile frmAttackFile = new frmAttackFile(rowData, this._TreatmentId, this.loginName, RefeshAfterAttackFile);
                frmAttackFile.ShowDialog();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void loadViewSign(long? documentID)
        {
            try
            {
                CommonParam paramCommon = new CommonParam();
                List<V_EMR_SIGN> listSign = null;
                EmrSignViewFilter filter = new EmrSignViewFilter();
                filter.ORDER_DIRECTION = "ASC";
                filter.ORDER_FIELD = "NUM_ORDER";
                filter.DOCUMENT_ID = documentID;
                listSign = new BackendAdapter(paramCommon).Get<List<V_EMR_SIGN>>(EMR.URI.EmrSign.GET_VIEW, ApiConsumers.EmrConsumer, filter, paramCommon);

                gridViewSign.GridControl.DataSource = listSign;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void gridViewSign_CustomUnboundColumnData(object sender, CustomColumnDataEventArgs e)
        {
            try
            {
                V_EMR_SIGN pData = (V_EMR_SIGN)((IList)((BaseView)sender).DataSource)[e.ListSourceRowIndex];
                if (e.IsGetData && e.Column.UnboundType != UnboundColumnType.Bound)
                {
                    if (e.Column.FieldName == "STT")
                    {
                        e.Value = e.ListSourceRowIndex + 1 + startPage;
                    }
                    else if (e.Column.FieldName == "SIGN_TIME_str")
                    {
                        e.Value = Inventec.Common.DateTime.Convert.TimeNumberToTimeString(pData.SIGN_TIME ?? 0);
                    }
                    else if (e.Column.FieldName == "User")
                    {
                        if (pData.FLOW_ID.HasValue)
                        {
                            if (!String.IsNullOrWhiteSpace(pData.LOGINNAME))
                            {
                                e.Value = String.Format("{0}({1}-{2})", pData.FLOW_NAME, pData.LOGINNAME ?? "", pData.USERNAME ?? "");
                            }
                            else
                            {
                                e.Value = pData.FLOW_NAME;
                            }
                        }
                        else if (!String.IsNullOrWhiteSpace(pData.LOGINNAME))
                        {
                            e.Value = pData.LOGINNAME + "-" + pData.USERNAME;
                        }
                        else
                        {
                            if (!String.IsNullOrWhiteSpace(pData.RELATION_NAME))
                            {
                                e.Value = !string.IsNullOrEmpty(pData.CARD_CODE) ? string.Format("{0}({1})", pData.RELATION_PEOPLE_NAME, pData.CARD_CODE) : pData.RELATION_PEOPLE_NAME;
                            }
                            else
                            {
                                e.Value = pData.VIR_PATIENT_NAME;
                            }
                        }
                    }
                    else if (e.Column.FieldName == "REJECT_TIME_str")
                    {
                        e.Value = Inventec.Common.DateTime.Convert.TimeNumberToTimeString(pData.REJECT_TIME ?? 0);
                    }
                    else if (e.Column.FieldName == "TITLE_STR")
                    {
                        if (!String.IsNullOrWhiteSpace(pData.PATIENT_CODE) && !String.IsNullOrWhiteSpace(pData.RELATION_NAME))
                        {
                            e.Value = pData.RELATION_NAME;
                        }
                        else
                        {
                            e.Value = pData.TITLE;
                        }
                    }
                    if (e.Column.FieldName == "RejectTime_LD")
                    {
                        if (!String.IsNullOrWhiteSpace(pData.REJECT_REASON))
                        {
                            e.Value = pData.REJECT_REASON;
                        }
                    }
                    if (e.Column.FieldName == "CANCEL_TIME_str")
                    {
                        e.Value = Inventec.Common.DateTime.Convert.TimeNumberToTimeString(pData.CANCEL_TIME ?? 0);
                    }

                    gridControlSign.RefreshDataSource();
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void cboType_Properties_ButtonClick(object sender, DevExpress.XtraEditors.Controls.ButtonPressedEventArgs e)
        {
            try
            {
                if (e.Button.Kind == ButtonPredefines.Delete)
                {
                    cboType.Properties.Buttons[1].Visible = true;
                    cboType.EditValue = null;
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void bbtnsearch_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            btnSearch_Click(null, null);
        }

        private void btnAttack_Click(object sender, EventArgs e)
        {
            try
            {
                if (!btnAttack.Enabled) return;
                frmAttackFile frmAttackFile = new frmAttackFile(this._TreatmentId, this.loginName, RefeshAfterAttackFile);
                frmAttackFile.ShowDialog();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void RefeshAfterAttackFile()
        {
            try
            {
                FillDatagctFormList();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void checkIncludeDelete_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                btnSearch_Click(null, null);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        /// <summary>
        /// Đang chọn trạng thái "Đã hủy": chỉ hiển thị văn bản đã xóa/hủy, không áp dụng chế độ xem gộp
        /// </summary>
        private bool IsStatusDaHuy()
        {
            return STATUS__DA_HUY.Equals(cboStatus.EditValue as string);
        }

        private void InitCancelInfoColumns()
        {
            try
            {
                this.cancelInfoColumns = new List<DevExpress.XtraTreeList.Columns.TreeListColumn>();
                this.cancelInfoColumns.Add(CreateCancelInfoColumn("Người hủy", "CANCEL_USER_DISPLAY", 150));
                this.cancelInfoColumns.Add(CreateCancelInfoColumn("Lý do hủy", "CANCEL_REASON_DISPLAY", 150));
                this.cancelInfoColumns.Add(CreateCancelInfoColumn("Thời gian hủy", "CANCEL_TIME_DISPLAY", 110));
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private DevExpress.XtraTreeList.Columns.TreeListColumn CreateCancelInfoColumn(string caption, string fieldName, int width)
        {
            DevExpress.XtraTreeList.Columns.TreeListColumn column = this.treeListDocument.Columns.Add();
            column.Caption = caption;
            column.FieldName = fieldName;
            column.Name = "treeListColumn" + fieldName;
            column.UnboundType = DevExpress.XtraTreeList.Data.UnboundColumnType.String;
            column.OptionsColumn.AllowEdit = false;
            column.Width = width;
            column.Visible = false;
            return column;
        }

        /// <summary>
        /// Hiện 3 cột Người hủy, Lý do hủy, Thời gian hủy ngay sau cột Trạng thái khi đang xem văn bản hủy
        /// </summary>
        private void SetCancelInfoColumnsVisible(bool isShow)
        {
            try
            {
                if (this.cancelInfoColumns == null || this.cancelInfoColumns.Count == 0)
                    return;

                if (!isShow)
                {
                    foreach (var column in this.cancelInfoColumns)
                    {
                        column.Visible = false;
                    }
                    return;
                }

                int index = treeListColumn5.Visible ? treeListColumn5.VisibleIndex + 1 : this.treeListDocument.VisibleColumns.Count;
                foreach (var column in this.cancelInfoColumns)
                {
                    column.VisibleIndex = index;
                    index++;
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void checkGroupType_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                if (this.isInit)
                {
                    return;
                }
                WaitingManager.Show();
                this.SaveStateControlGroupType();
                this.ProcessGroupRow();
                this.FillDatagctFormList();
                this.pictureEdit1.Image = imageCheck.Images[0];
                WaitingManager.Hide();
            }
            catch (Exception ex)
            {
                WaitingManager.Hide();
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void ProcessGroupRow()
        {
            try
            {
                if (checkGroupType.Checked)
                {
                    layoutControlItem17.Visibility = DevExpress.XtraLayout.Utils.LayoutVisibility.Never;

                    treeListColumnDOCUMENT_TYPE_NAME.Visible = false;
                    treeListColumnDOCUMENT_TYPE_NAME.VisibleIndex = -1;
                    treeListDocument.CollapseAll();

                }
                else
                {
                    layoutControlItem17.Visibility = DevExpress.XtraLayout.Utils.LayoutVisibility.Always;
                    if (!treeListColumnDOCUMENT_TYPE_NAME.Visible)
                    {
                        treeListColumnDOCUMENT_TYPE_NAME.Visible = true;
                        treeListColumnDOCUMENT_TYPE_NAME.VisibleIndex = 4;
                        treeListColumn1.Width = 30;
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void SaveStateControlGroupType()
        {
            try
            {
                HIS.Desktop.Library.CacheClient.ControlStateRDO csAddOrUpdate = (this.currentControlStateRDO != null && this.currentControlStateRDO.Count > 0) ? this.currentControlStateRDO.Where(o => o.KEY == ControlStateConstant.CHECK_GROUP_TYPE && o.MODULE_LINK == ControlStateConstant.MODULE_LINK).FirstOrDefault() : null;
                Inventec.Common.Logging.LogSystem.Debug(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => csAddOrUpdate), csAddOrUpdate));
                if (csAddOrUpdate != null)
                {
                    csAddOrUpdate.VALUE = (checkGroupType.Checked ? "1" : "");
                }
                else
                {
                    csAddOrUpdate = new HIS.Desktop.Library.CacheClient.ControlStateRDO();
                    csAddOrUpdate.KEY = ControlStateConstant.CHECK_GROUP_TYPE;
                    csAddOrUpdate.VALUE = (checkGroupType.Checked ? "1" : "");
                    csAddOrUpdate.MODULE_LINK = ControlStateConstant.MODULE_LINK;
                    if (this.currentControlStateRDO == null)
                        this.currentControlStateRDO = new List<HIS.Desktop.Library.CacheClient.ControlStateRDO>();
                    this.currentControlStateRDO.Add(csAddOrUpdate);
                }
                this.controlStateWorker.SetData(this.currentControlStateRDO);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void treeListDocument_CustomUnboundColumnData(object sender, DevExpress.XtraTreeList.TreeListCustomColumnDataEventArgs e)
        {
            try
            {
                if (e.IsGetData && e.Row != null)
                {
                    EmrDocumentADO pData = e.Row as EmrDocumentADO;
                    if (pData != null && pData.ID > 0)
                    {
                        if (e.Column.FieldName == "STT")
                        {
                            e.Value = pData.CUSTOM_NUM_ORDER > 0 ? (long?)pData.CUSTOM_NUM_ORDER : null;
                        }
                        else if (e.Column.FieldName == "Status_Str")
                        {
                            if (pData.IS_DELETE == 1)//xóa
                            {
                                e.Value = "Xóa";
                            }
                            else if (pData.REJECTER != null)//từ chối
                            {
                                e.Value = "Từ chối";
                            }
                            else if (pData.REJECTER == null && (pData.NEXT_SIGNER != null || pData.SIGNERS == null))//Đang ký
                            {
                                e.Value = "Đang ký";
                            }
                            else if (pData.REJECTER == null && pData.NEXT_SIGNER == null && pData.SIGNERS != null)
                            {
                                e.Value = "Đã hoàn thành";
                            }
                        }
                        else if (e.Column.FieldName == "CREATE_TIME_str")
                        {
                            e.Value = Inventec.Common.DateTime.Convert.TimeNumberToTimeString(pData.CREATE_TIME ?? 0);
                        }
                        else if (e.Column.FieldName == "CREATOR")
                        {
                            e.Value = pData.CREATOR;
                        }
                        else if (e.Column.FieldName == "DOCUMENT_TIME_DISPLAY")
                        {
                            e.Value = Inventec.Common.DateTime.Convert.TimeNumberToTimeString(pData.DOCUMENT_TIME ?? 0);
                        }
                        else if (e.Column.FieldName == "CANCEL_USER_DISPLAY")
                        {
                            if (pData.IS_DELETE == 1)
                            {
                                e.Value = String.IsNullOrWhiteSpace(pData.CANCEL_LOGINNAME) ? pData.CANCEL_USERNAME : String.Format("{0} ({1})", pData.CANCEL_USERNAME, pData.CANCEL_LOGINNAME);
                            }
                        }
                        else if (e.Column.FieldName == "CANCEL_REASON_DISPLAY")
                        {
                            if (pData.IS_DELETE == 1)
                            {
                                e.Value = pData.CANCEL_REASON;
                            }
                        }
                        else if (e.Column.FieldName == "CANCEL_TIME_DISPLAY")
                        {
                            //Không có trường thời gian hủy riêng: văn bản đã hủy thì thời gian sửa cuối là lúc hủy
                            if (pData.IS_DELETE == 1 && pData.MODIFY_TIME.HasValue)
                            {
                                e.Value = Inventec.Common.DateTime.Convert.TimeNumberToTimeString(pData.MODIFY_TIME.Value);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void treeListDocument_CustomNodeCellEdit(object sender, DevExpress.XtraTreeList.GetCustomNodeCellEditEventArgs e)
        {
            try
            {
                var data = treeListDocument.GetDataRecordByNode(e.Node) as EmrDocumentADO;
                if (data != null && data.ID > 0)
                {
                    string creator = data.CREATOR;
                    long storeTime = (data.STORE_TIME ?? 0);
                    if (e.Column.FieldName == "DELETE")
                    {
                        if (this.isStore)
                        {
                            e.RepositoryItem = repositoryItem__Delete_D;
                        }
                        else if (creator == this.loginName && storeTime <= 0 && data.IS_DELETE != 1)
                        {
                            e.RepositoryItem = repositoryItem__Delete_E;
                        }
                        else if (data.IS_CAPTURE == 1)
                        {
                            e.RepositoryItem = repositoryItem__Delete_E;
                        }
                        else
                        {
                            e.RepositoryItem = repositoryItem__Delete_D;
                        }
                    }
                    else if (e.Column.FieldName == "ATTACK")
                    {
                        e.RepositoryItem = repositoryItembtnAttack;
                    }
                    else if (e.Column.FieldName == "SETING_SIGN")
                    {
                        if (this.isStore)
                        {
                            e.RepositoryItem = repositoryItem__SetingSign_D;
                        }
                        else if (storeTime <= 0 && data.IS_DELETE != 1 && (data.COUNT_RESIGN_FAILED == null || data.COUNT_RESIGN_FAILED <= 0))
                        {
                            e.RepositoryItem = repositoryItem__SetingSign_E;
                        }
                        else
                        {
                            e.RepositoryItem = repositoryItem__SetingSign_D;
                        }
                    }
                    else if (e.Column.FieldName == "Edit")
                    {
                        if (!this.isStore && creator == this.loginName)
                        {
                            e.RepositoryItem = repEdit_Enable;
                        }
                        else
                        {
                            e.RepositoryItem = repEdit_Disable;
                        }
                    }

                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void treeListDocument_NodeCellStyle(object sender, DevExpress.XtraTreeList.GetCustomNodeCellStyleEventArgs e)
        {
            try
            {
                var data = treeListDocument.GetDataRecordByNode(e.Node) as EmrDocumentADO;
                if (data != null)
                {
                    if (data.ID == 0)
                    {
                        e.Appearance.Font = new System.Drawing.Font(e.Appearance.Font, System.Drawing.FontStyle.Bold);
                    }
                    else
                    {
                        if (data.IS_DELETE == 1)//Đã xóa
                        {
                            e.Appearance.ForeColor = Color.Red;
                            e.Appearance.Font = new System.Drawing.Font(e.Appearance.Font, System.Drawing.FontStyle.Strikeout);//gạch
                        }
                        else if (data.COUNT_RESIGN_FAILED != null && data.COUNT_RESIGN_FAILED > 0)
                        {
                            e.Appearance.ForeColor = Color.Maroon;
                        }
                        else if (!string.IsNullOrEmpty(data.REJECTER))//Từ chối
                        {
                            e.Appearance.ForeColor = Color.Red;
                        }
                        else if (data.COUNT_RESIGN_WAIT != null && data.COUNT_RESIGN_WAIT > 0)
                        {
                            e.Appearance.ForeColor = Color.Green;
                        }
                        else if (string.IsNullOrEmpty(data.REJECTER) && (!string.IsNullOrEmpty(data.NEXT_SIGNER) || data.SIGNERS == null))//Đang ký
                        {
                            e.Appearance.ForeColor = Color.Blue;
                        }
                        else//Đã ký
                        {
                            e.Appearance.ForeColor = Color.Black;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        /// <summary>
        /// Đánh dấu văn bản ký trùng: cùng hồ sơ + loại văn bản + HIS_CODE, có chung ít nhất 1 người đã ký
        /// và đã có bản tạo sau (chưa hủy) => bản cũ hiển thị dấu "!", đứng ngay dưới bản mới nhất
        /// </summary>
        private void MarkDuplicateDocuments(List<EmrDocumentADO> listData)
        {
            foreach (var doc in listData)
            {
                doc.IsOlderDuplicate = false;
                doc.DuplicateAnchorId = doc.ID;
                doc.NewestDocumentCode = null;
                doc.NewestCreateTime = null;
                doc.SortDocTime = doc.DOCUMENT_TIME;
                doc.SortCreateTime = doc.CREATE_TIME;
                doc.DupRank = 0;
            }

            //Key khác 1 hoặc null: không đánh dấu => khóa sắp xếp trùng giá trị gốc, hiển thị như cũ
            if (!Config.ConfigKey.IsWarningDuplicateSignedDocument || IsMergeDocument)
                return;

            var groups = listData
                .Where(o => o.ID > 0 && o.IS_DELETE != 1 && !string.IsNullOrEmpty(o.HIS_CODE) && !string.IsNullOrEmpty(o.SIGNERS))
                .GroupBy(o => new { o.TREATMENT_ID, o.DOCUMENT_TYPE_ID, o.HIS_CODE });

            foreach (var group in groups)
            {
                var docs = group.OrderByDescending(o => o.CREATE_TIME).ThenByDescending(o => o.ID).ToList();
                if (docs.Count < 2)
                    continue;

                for (int i = 1; i < docs.Count; i++)
                {
                    var signers = SplitSigners(docs[i].SIGNERS);
                    var newer = docs.Take(i).FirstOrDefault(o => SplitSigners(o.SIGNERS).Overlaps(signers));
                    if (newer == null)
                        continue;

                    //Bản mới được xử lý trước nên khóa của newer đã là khóa của bản mới nhất trong chuỗi
                    docs[i].IsOlderDuplicate = true;
                    docs[i].DuplicateAnchorId = newer.DuplicateAnchorId;
                    docs[i].NewestDocumentCode = newer.DOCUMENT_CODE;
                    docs[i].NewestCreateTime = newer.CREATE_TIME;
                    docs[i].SortDocTime = newer.SortDocTime;
                    docs[i].SortCreateTime = newer.SortCreateTime;
                    docs[i].DupRank = i;
                }
            }
        }

        private HashSet<string> SplitSigners(string signers)
        {
            return new HashSet<string>(signers.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()), StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Dùng cho nhánh giữ nguyên thứ tự server trả về: chuyển bản cũ xuống ngay dưới bản mới nhất của nó
        /// </summary>
        private List<EmrDocumentADO> PlaceOlderDuplicatesUnderNewest(List<EmrDocumentADO> listData)
        {
            var olders = listData.Where(o => o.IsOlderDuplicate).ToList();
            if (olders.Count == 0)
                return listData;

            var result = new List<EmrDocumentADO>();
            foreach (var doc in listData.Where(o => !o.IsOlderDuplicate))
            {
                result.Add(doc);
                result.AddRange(olders.Where(o => o.DuplicateAnchorId == doc.ID).OrderBy(o => o.DupRank));
            }
            result.AddRange(olders.Where(o => !result.Contains(o)));
            return result;
        }

        private void treeListDocument_CustomDrawNodeCell(object sender, DevExpress.XtraTreeList.CustomDrawNodeCellEventArgs e)
        {
            try
            {
                if (e.Column.FieldName != "DOCUMENT_DISPLAY")
                    return;
                var data = treeListDocument.GetDataRecordByNode(e.Node) as EmrDocumentADO;
                if (data == null || !data.IsOlderDuplicate)
                    return;

                e.Appearance.FillRectangle(e.Cache, e.Bounds);

                System.Drawing.Rectangle iconRect = new System.Drawing.Rectangle(e.Bounds.X + 1, e.Bounds.Y + (e.Bounds.Height - 14) / 2, 14, 14);
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                e.Graphics.FillEllipse(Brushes.DarkOrange, iconRect);
                using (var iconFont = new System.Drawing.Font("Tahoma", 8, System.Drawing.FontStyle.Bold))
                using (var format = new StringFormat() { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    e.Graphics.DrawString("!", iconFont, Brushes.White, iconRect, format);
                }
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.Default;

                System.Drawing.Rectangle textRect = new System.Drawing.Rectangle(iconRect.Right + 3, e.Bounds.Y, e.Bounds.Right - iconRect.Right - 3, e.Bounds.Height);
                e.Appearance.DrawString(e.Cache, e.CellText, textRect);
                e.Handled = true;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void toolTipController1_GetActiveObjectInfo(object sender, DevExpress.Utils.ToolTipControllerGetActiveObjectInfoEventArgs e)
        {
            try
            {
                if (e.SelectedControl != treeListDocument)
                    return;
                var hit = treeListDocument.CalcHitInfo(e.ControlMousePosition);
                if (hit.Node == null || hit.Column == null || hit.Column.FieldName != "DOCUMENT_DISPLAY")
                    return;
                var data = treeListDocument.GetDataRecordByNode(hit.Node) as EmrDocumentADO;
                if (data == null || !data.IsOlderDuplicate)
                    return;

                string text = String.Format("Văn bản trùng - đã có bản ký mới hơn (Mã VB: {0}, tạo lúc {1}). Bạn có thể xem lại hoặc xóa văn bản này.", data.NewestDocumentCode, Inventec.Common.DateTime.Convert.TimeNumberToTimeString(data.NewestCreateTime ?? 0));
                e.Info = new DevExpress.Utils.ToolTipControlInfo(hit.Node.Id + "_duplicate", text);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void treeListDocument_Click(object sender, EventArgs e)
        {
            try
            {
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void treeListDocument_KeyDown(object sender, KeyEventArgs e)
        {
            try
            {
                EmrDocumentADO rowEmrDocumentData = (EmrDocumentADO)treeListDocument.GetDataRecordByNode(treeListDocument.FocusedNode);
                if (checkGroupType.Checked)
                {
                    if (e.KeyCode == Keys.Right)
                    {
                        treeListDocument.FocusedNode.Expanded = true;
                    }
                    else if (e.KeyCode == Keys.Left)
                    {
                        treeListDocument.FocusedNode.Expanded = false;
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void treeListDocument_FocusedNodeChanged(object sender, FocusedNodeChangedEventArgs e)
        {
            try
            {
                if (isInit && checkGroupType.Checked)
                {
                    return;
                }

                EmrDocumentADO rowEmrDocumentData = (EmrDocumentADO)treeListDocument.GetDataRecordByNode(treeListDocument.FocusedNode);
                Inventec.Common.Logging.LogSystem.Debug("treeListDocument_FocusedNodeChanged:" + Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => rowEmrDocumentData), rowEmrDocumentData));

                if (!treeListDocument.FocusedNode.HasChildren && rowEmrDocumentData != null && rowEmrDocumentData.ID > 0)
                {
                    currentPage = lstDataPage.IndexOf(rowEmrDocumentData);
                    Inventec.Common.Logging.LogSystem.Info("currentPage: " + currentPage);
                    WaitingManager.Show();
                    LoadPdf(rowEmrDocumentData);
                    this.layoutControl1.Refresh();
                    curentEmrDocument = rowEmrDocumentData;
                    Inventec.Common.Logging.LogSystem.Warn("CURRENT EMR ______________________");
                    loadViewSign(rowEmrDocumentData.ID);
                    WaitingManager.Hide();
                }
                if (currentPage > 0)
                {
                    this.btnFirst.Enabled = true;
                    this.btnPrevious.Enabled = true;
                }
                else if (currentPage < lstDataPage.Count - 1)
                {
                    this.btnNext.Enabled = true;
                    this.btnLast.Enabled = true;
                }
                else if (currentPage == 0)
                {
                    this.btnFirst.Enabled = false;
                    this.btnPrevious.Enabled = false;
                }
                else if (currentPage == lstDataPage.Count - 1)
                {
                    this.btnNext.Enabled = false;
                    this.btnLast.Enabled = false;
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void treeListDocument_MouseDown(object sender, MouseEventArgs e)
        {
            try
            {
                if ((Control.ModifierKeys & Keys.Control) != Keys.Control)
                {
                    TreeList view = sender as TreeList;
                    TreeListHitInfo hi = view.CalcHitInfo(e.Location);
                    if (hi.HitInfoType == HitInfoType.NodeCheckBox)
                    {
                        if (hi.Node.Nodes.Count == 0)
                        {
                            EmrDocumentADO rowData = (EmrDocumentADO)view.GetDataRecordByNode(hi.Node);
                            if (hi.Node.Checked)
                            {
                                rowData.IsChecked = false;
                                int s = listData.Where(o => o.IsChecked == false && o.ID > 0).Count();
                                if (s == listData.Where(o => o.ID > 0).Count())
                                {
                                    pictureEdit1.Image = imageCheck.Images[0];
                                }
                                else
                                {
                                    pictureEdit1.Image = imageCheck.Images[1];
                                }
                            }
                            else
                            {
                                rowData.IsChecked = true;
                                int s = listData.Where(o => o.IsChecked == true && o.ID > 0).Count();

                                if (s == listData.Where(o => o.ID > 0).Count())
                                {
                                    pictureEdit1.Image = imageCheck.Images[2];
                                }
                                else
                                {
                                    pictureEdit1.Image = imageCheck.Images[1];
                                }
                            }
                        }
                        else
                        {
                            if (hi.Node.Checked)
                            {
                                listNumOrderDocument.Clear();
                                NodeIsChecked(view, hi.Node.Nodes, false);
                                int s = listData.Where(o => o.IsChecked == false && o.ID > 0).Count();
                                if (s == listData.Where(o => o.ID > 0).Count())
                                {
                                    pictureEdit1.Image = imageCheck.Images[0];
                                }
                                else
                                {
                                    pictureEdit1.Image = imageCheck.Images[1];
                                }
                            }
                            else
                            {
                                listNumOrderDocument.Clear();
                                NodeIsChecked(view, hi.Node.Nodes, true);
                                int s = listData.Where(o => o.IsChecked == true && o.ID > 0).Count();

                                if (s == listData.Where(o => o.ID > 0).Count())
                                {
                                    pictureEdit1.Image = imageCheck.Images[2];
                                }
                                else
                                {
                                    pictureEdit1.Image = imageCheck.Images[1];
                                }
                                Inventec.Common.Logging.LogSystem.Info("s: " + s + " listData.Where(o => o.ID > 0).Count(): " +
                                    (listData.Where(o => o.ID > 0).Count()));
                            }
                        }
                    }
                    listDataTrue = new List<EmrDocumentADO>();
                    if (this.listData != null && this.listData.Count > 0)
                    {
                        listDataTrue = this.listData.Where(o => o.IsChecked == true && o.ID > 0).OrderBy(p => p.CUSTOM_NUM_ORDER).ToList();
                    }
                    if (listDataTrue != null && listDataTrue.Count > 0)
                    {
                        this.btnPrint.Enabled = controlAcs != null && controlAcs.FirstOrDefault(o => o.CONTROL_CODE == "EMR000002") != null;

                        this.btnDownload.Enabled = controlAcs != null && controlAcs.FirstOrDefault(o => o.CONTROL_CODE == "EMR000003") != null;
                        this.btnHomeRelativeSign.Enabled = true;
                        this.btnPatientSign.Enabled = true;
                    }
                    else
                    {
                        this.btnHomeRelativeSign.Enabled = false;
                        this.btnPatientSign.Enabled = false;
                        this.btnPrint.Enabled = false;
                        this.btnDownload.Enabled = false;
                    }
                    SetStateButtonDelete();
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }
        private void SetCheckedRecursive(TreeList view, TreeListNode parentNode, bool isChecked)
        {
            foreach (TreeListNode node in parentNode.Nodes)
            {
                node.Checked = isChecked;

                var data = view.GetDataRecordByNode(node) as EmrDocumentADO;
                if (data != null)
                {
                    data.IsChecked = isChecked;
                }

                if (node.HasChildren)
                {
                    SetCheckedRecursive(view, node, isChecked);
                }
            }
        }

        private void SetStateButtonDelete()
        {
            try
            {
                if (this.listDataTrue != null && this.listDataTrue.Count > 0)
                {
                    this.btnDelete.Enabled = false;
                    bool canDelete = true;
                    string loginName = Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginName();
                    foreach (var item in this.listDataTrue)
                    {
                        if (item.CREATOR != loginName)
                            canDelete = false;
                    }
                    if (canDelete)
                        this.btnDelete.Enabled = true;
                }
                else
                {
                    this.btnDelete.Enabled = false;
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void NodeIsChecked(TreeList view, DevExpress.XtraTreeList.Nodes.TreeListNodes Nodes, bool check)
        {
            try
            {
                long stt = 1;
                foreach (var item in Nodes)
                {
                    EmrDocumentADO rowData = (EmrDocumentADO)view.GetDataRecordByNode((DevExpress.XtraTreeList.Nodes.TreeListNode)item);
                    if (rowData.ID > 0)
                    {
                        listNumOrderDocument.Add(new NumOrderDocumentSDO
                        {
                            IdDocument = rowData.ID,
                            STT = stt++
                        });
                        rowData.IsChecked = check;
                    }
                    else
                    {
                        DevExpress.XtraTreeList.Nodes.TreeListNode listNode = (DevExpress.XtraTreeList.Nodes.TreeListNode)item;
                        NodeIsChecked(view, listNode.Nodes, check);
                    }
                }
                CreateNumOrderDocuments();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }

        }
        //private void NodeIsChecked(TreeList treeList, TreeListNodes nodes, bool isChecked, ref long stt)
        //{
        //    foreach (TreeListNode node in nodes)
        //    {
        //        node.Checked = isChecked;

        //        EmrDocumentADO data = treeList.GetDataRecordByNode(node) as EmrDocumentADO;
        //        if (data != null)
        //        {
        //            data.IsChecked = isChecked;
        //            if (isChecked)
        //            {
        //                data.CUSTOM_NUM_ORDER = stt++;
        //                if (!listNumOrderDocument.Any(x => x.IdDocument == data.ID))
        //                {
        //                    listNumOrderDocument.Add(new NumOrderDocumentSDO
        //                    {
        //                        IdDocument = data.ID,
        //                        STT = data.CUSTOM_NUM_ORDER ?? 0
        //                    });
        //                }
        //            }
        //            else
        //            {
        //                data.CUSTOM_NUM_ORDER = null;
        //                listNumOrderDocument.RemoveAll(x => x.IdDocument == data.ID);
        //            }
        //        }

        //        if (node.HasChildren)
        //        {
        //            NodeIsChecked(treeList, node.Nodes, isChecked, ref stt);
        //        }
        //    }
        //}       
        private void CreateNumOrderDocuments()
        {
            if (treeListDocument == null) return;
            listNumOrderDocument.Clear();
            int stt = 1;
            CollectCheckedNodes(treeListDocument, treeListDocument.Nodes, listNumOrderDocument, ref stt);
        }

        private void CollectCheckedNodes(TreeList view, DevExpress.XtraTreeList.Nodes.TreeListNodes nodes, List<NumOrderDocumentSDO> outputList, ref int stt)
        {
            foreach (DevExpress.XtraTreeList.Nodes.TreeListNode node in nodes)
            {
                EmrDocumentADO data = view.GetDataRecordByNode(node) as EmrDocumentADO;
                if (data != null && data.IsChecked && data.ID > 0)
                {
                    outputList.Add(new NumOrderDocumentSDO
                    {
                        IdDocument = data.ID,
                        STT = stt++
                    });
                }
                if (node.HasChildren)
                {
                    CollectCheckedNodes(view, node.Nodes, outputList, ref stt);
                }
            }
        }


        internal static void InsertPage1(Stream sourceStream, string sourceFile, Dictionary<long, string> fileListJoin, string desFileJoined, List<EMR_SIGN> signAlls, long documentId, bool IsGroup = false)
        {
            List<string> joinStreams = new List<string>();
            if (fileListJoin != null && fileListJoin.Count > 0)
            {
                iTextSharp.text.pdf.PdfReader reader1 = null;
                Stream sourceStreamCopy = new MemoryStream();
                if (!String.IsNullOrEmpty(sourceFile) && File.Exists(sourceFile))
                {
                    reader1 = new iTextSharp.text.pdf.PdfReader(sourceFile);
                    using (FileStream file = new FileStream(sourceFile, FileMode.Open, FileAccess.Read))
                        file.CopyTo(sourceStreamCopy);
                }
                else if (sourceStream != null)
                {
                    sourceStream.Position = 0;
                    sourceStreamCopy = new MemoryStream();
                    sourceStream.CopyTo(sourceStreamCopy);
                    sourceStream.Position = 0;
                    reader1 = new iTextSharp.text.pdf.PdfReader(sourceStream);
                }

                string output = Utils.GenerateTempFileWithin();
                if (signAlls != null && signAlls.Count > 0)
                {
                    ProcessInsertPatientSign(reader1, output, documentId, signAlls, "SignStream");
                }
                else
                {
                    sourceStreamCopy.Position = 0;
                    Utils.ByteToFile(Utils.StreamToByte(sourceStreamCopy), output);
                }
                joinStreams.Add(output);
                int pageCount = reader1.NumberOfPages;
                iTextSharp.text.Rectangle pageSize = reader1.GetPageSizeWithRotation(reader1.NumberOfPages);
                iTextSharp.text.Rectangle pageSize1 = new iTextSharp.text.Rectangle(pageSize.Left, pageSize.Bottom, pageSize.Right, (pageSize.Bottom + pageSize.Height), pageSize.Rotation);

                foreach (var item in fileListJoin)
                {
                    int lIndex1 = item.Value.LastIndexOf(".");
                    string EXTENSION = item.Value.Substring(lIndex1 > 0 ? lIndex1 + 1 : lIndex1);
                    if (EXTENSION != "pdf")
                    {
                        MemoryStream stream = null;
                        if (File.Exists(item.Value))
                        {
                            using (var streamSource = new FileStream(item.Value, FileMode.Open, FileAccess.Read, FileShare.Read))
                            {
                                streamSource.Position = 0;
                                stream = new MemoryStream();
                                streamSource.CopyTo(stream);
                            }
                        }
                        else
                            stream = Inventec.Fss.Client.FileDownload.GetFile(item.Value);
                        stream.Position = 0;
                        string convertTpPdf = Utils.GenerateTempFileWithin();
                        Inventec.Common.Logging.LogSystem.Debug(Inventec.Common.Logging.LogUtil.TraceData("Đây là dữ liệu convertTpPdf: " + Inventec.Common.Logging.LogUtil.GetMemberName(() => convertTpPdf), convertTpPdf));
                        Stream streamConvert = new FileStream(convertTpPdf, FileMode.Create, FileAccess.Write);
                        iTextSharp.text.Document iTextdocument = new iTextSharp.text.Document(pageSize1, 0, 0, 0, 0);
                        iTextSharp.text.pdf.PdfWriter writer = iTextSharp.text.pdf.PdfWriter.GetInstance(iTextdocument, streamConvert);
                        iTextdocument.Open();
                        writer.Open();

                        iTextSharp.text.Image img = iTextSharp.text.Image.GetInstance(stream);
                        if (img.Height > img.Width)
                        {
                            float percentage = 0.0f;
                            percentage = pageSize.Height / img.Height;
                            img.ScalePercent(percentage * 100);
                        }
                        else
                        {
                            float percentage = 0.0f;
                            percentage = pageSize.Width / img.Width;
                            img.ScalePercent(percentage * 100);
                        }
                        iTextdocument.Add(img);
                        iTextdocument.Close();
                        writer.Close();
                        joinStreams.Add(convertTpPdf);
                    }
                    else
                    {
                        MemoryStream stream = null;
                        if (File.Exists(item.Value))
                        {
                            using (var streamSource = new FileStream(item.Value, FileMode.Open, FileAccess.Read, FileShare.Read))
                            {
                                streamSource.Position = 0;
                                stream = new MemoryStream();
                                streamSource.CopyTo(stream);
                            }
                        }
                        else
                            stream = Inventec.Fss.Client.FileDownload.GetFile(item.Value);

                        if (stream != null && stream.Length > 0)
                        {
                            stream.Position = 0;
                            string pdfAddFile = Utils.GenerateTempFileWithin();
                            Utils.ByteToFile(Utils.StreamToByte(stream), pdfAddFile);
                            joinStreams.Add(pdfAddFile);
                            if (signAlls != null && signAlls.Count > 0 && signAlls.Where(o => o.IS_SIGN_ELECTRONIC == 1 && o.COOR_X_RECTANGLE > 0 && o.COOR_Y_RECTANGLE > 0 && o.DOCUMENT_ID == item.Key).ToList().Count > 0)
                            {
                                stream.Position = 0;
                                var reader2g = new PdfReader(stream);
                                ProcessInsertPatientSign(reader2g, pdfAddFile, item.Key, signAlls, "JoinFile");
                            }
                        }
                        else
                        {
                            Inventec.Common.Logging.LogSystem.Error("Loi convert va luu tam file pdf tu server fss ve may tram____item=" + item);
                        }
                    }
                }
                Stream currentStream = File.Open(desFileJoined, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite);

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
                    reader1.Close();
                }
                catch { }

                try
                {
                    if (sourceStream != null)
                        sourceStream.Close();
                }
                catch { }

                try
                {
                    pdfConcat.Close();
                }
                catch { }

                foreach (var file in joinStreams)
                {
                    try
                    {
                        File.Delete(file);
                    }
                    catch { }
                }
            }
        }

        //internal static void InsertPage1Optimized(Stream sourceStream, string sourceFile, Dictionary<long, string> fileListJoin, string desFileJoined, List<EMR_SIGN> signAlls, long documentId, bool isAddPatientSign = false)
        //{
        //    var outputStream = new FileStream(desFileJoined, FileMode.Create, FileAccess.Write);
        //    var pdfConcat = new PdfConcatenate(outputStream);
        //    string sourceSignedTemp = null;
        //    List<string> signedJoinTemps = new List<string>();
        //    try
        //    {
        //        bool hasSourceSign = isAddPatientSign && signAlls != null && signAlls.Count > 0;

        //        // =========================
        //        // 1️⃣ ADD FILE GỐC
        //        // =========================
        //        if (!string.IsNullOrEmpty(sourceFile) && File.Exists(sourceFile))
        //        {
        //            if (hasSourceSign)
        //            {
        //                sourceSignedTemp = Utils.GenerateTempFileWithin();
        //                using (var reader = new PdfReader(sourceFile))
        //                {
        //                    ProcessInsertPatientSign(reader, sourceSignedTemp, documentId, signAlls, "ViewStream");
        //                }
        //                using (var reader = new PdfReader(sourceSignedTemp))
        //                {
        //                    pdfConcat.AddPages(reader);
        //                }
        //            }
        //            else
        //            {
        //                using (var reader = new PdfReader(sourceFile))
        //                {
        //                    pdfConcat.AddPages(reader);
        //                }
        //            }
        //        }
        //        else if (sourceStream != null)
        //        {
        //            sourceStream.Position = 0;
        //            if (hasSourceSign)
        //            {
        //                sourceSignedTemp = Utils.GenerateTempFileWithin();
        //                using (var reader = new PdfReader(sourceStream))
        //                {
        //                    ProcessInsertPatientSign(reader, sourceSignedTemp, documentId, signAlls, "ViewStream");
        //                }
        //                using (var reader = new PdfReader(sourceSignedTemp))
        //                {
        //                    pdfConcat.AddPages(reader);
        //                }
        //            }
        //            else
        //            {
        //                using (var reader = new PdfReader(sourceStream))
        //                {
        //                    pdfConcat.AddPages(reader);
        //                }
        //            }
        //        }
        //        // =========================
        //        // 2️⃣ ADD FILE JOIN
        //        // =========================
        //        if (fileListJoin == null || fileListJoin.Count == 0)
        //            return;

        //        foreach (var item in fileListJoin)
        //        {
        //            string path = item.Value;
        //            string ext = Path.GetExtension(path)?.ToLower();

        //            // ================= IMAGE
        //            if (ext != ".pdf")
        //            {
        //                string tempPdf = Path.Combine(
        //                    Path.GetTempPath(),
        //                    Guid.NewGuid().ToString("N") + ".pdf");

        //                using (var imgStream = File.Exists(path)
        //                        ? (Stream)new FileStream(path, FileMode.Open, FileAccess.Read)
        //                        : Inventec.Fss.Client.FileDownload.GetFile(path))
        //                using (var fs = new FileStream(tempPdf, FileMode.Create))
        //                using (var doc = new iTextSharp.text.Document())
        //                {
        //                    var writer = PdfWriter.GetInstance(doc, fs);
        //                    doc.Open();

        //                    var img = iTextSharp.text.Image.GetInstance(imgStream);
        //                    img.ScaleToFit(doc.PageSize.Width, doc.PageSize.Height);
        //                    doc.Add(img);

        //                    doc.Close();
        //                }

        //                using (var reader = new PdfReader(tempPdf))
        //                {
        //                    pdfConcat.AddPages(reader);
        //                }

        //                File.Delete(tempPdf);
        //            }
        //            // ================= PDF
        //            else
        //            {
        //                string pdfPath = path;
        //                bool downloadedTemp = false;

        //                if (!File.Exists(path))
        //                {
        //                    // download về file tạm (KHÔNG dùng byte[])
        //                    pdfPath = Path.Combine(
        //                        Path.GetTempPath(),
        //                        Guid.NewGuid().ToString("N") + ".pdf");

        //                    using (var stream = Inventec.Fss.Client.FileDownload.GetFile(path))
        //                    using (var fs = new FileStream(pdfPath, FileMode.Create))
        //                    {
        //                        stream.CopyTo(fs);
        //                    }
        //                    downloadedTemp = true;
        //                }

        //                bool needSign = isAddPatientSign
        //                    && signAlls != null
        //                    && signAlls.Any(o => o.IS_SIGN_ELECTRONIC == 1
        //                                      && o.COOR_X_RECTANGLE > 0
        //                                      && o.COOR_Y_RECTANGLE > 0
        //                                      && o.DOCUMENT_ID == item.Key);

        //                if (needSign)
        //                {
        //                    string signedPath = Path.Combine(
        //                        Path.GetTempPath(),
        //                        Guid.NewGuid().ToString("N") + ".pdf");
        //                    using (var reader = new PdfReader(pdfPath))
        //                    {
        //                        ProcessInsertPatientSign(reader, signedPath, item.Key, signAlls);
        //                    }
        //                    using (var reader = new PdfReader(signedPath))
        //                    {
        //                        pdfConcat.AddPages(reader);
        //                    }
        //                    signedJoinTemps.Add(signedPath);
        //                }
        //                else
        //                {
        //                    using (var reader = new PdfReader(pdfPath))
        //                    {
        //                        pdfConcat.AddPages(reader);
        //                    }
        //                }

        //                if (downloadedTemp)
        //                    File.Delete(pdfPath);
        //            }
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        Inventec.Common.Logging.LogSystem.Warn(ex);
        //    }
        //    finally
        //    {
        //        pdfConcat.Close();
        //        outputStream.Close();

        //        if (!string.IsNullOrEmpty(sourceSignedTemp))
        //        {
        //            try { File.Delete(sourceSignedTemp); } catch { }
        //        }
        //        foreach (var tmp in signedJoinTemps)
        //        {
        //            try { File.Delete(tmp); } catch { }
        //        }
        //    }
        //}

        internal static void InsertPage1Optimized(
    Stream sourceStream, string sourceFile,
    Dictionary<long, string> fileListJoin, string desFileJoined,
    List<EMR_SIGN> signAlls, long documentId, bool isAddPatientSign = false)
        {
            FileStream outputStream = null;
            PdfConcatenate pdfConcat = null;
            string sourceSignedTemp = null;
            List<string> signedJoinTemps = new List<string>();
            int totalPages = 0;   // ← đếm page đã add

            try
            {
                outputStream = new FileStream(desFileJoined, FileMode.Create, FileAccess.Write);
                pdfConcat = new PdfConcatenate(outputStream);

                bool hasSourceSign = isAddPatientSign && signAlls != null && signAlls.Count > 0;

                // =========================
                // 1️⃣ ADD FILE GỐC
                // =========================
                totalPages += TryAddSourceFile(
                    pdfConcat, sourceStream, sourceFile,
                    hasSourceSign, documentId, signAlls, out sourceSignedTemp);

                // =========================
                // 2️⃣ ADD FILE JOIN
                // =========================
                if (fileListJoin != null && fileListJoin.Count > 0)
                {
                    foreach (var item in fileListJoin)
                    {
                        totalPages += TryAddJoinItem(
                            pdfConcat, item.Key, item.Value,
                            isAddPatientSign, signAlls, signedJoinTemps);
                    }
                }

                Inventec.Common.Logging.LogSystem.Info(
                    string.Format("InsertPage1Optimized: totalPages={0}, des={1}", totalPages, desFileJoined));
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            finally
            {
                // Nếu 0 page được add → add 1 trang trắng ĐỂ pdfConcat.Close() không throw
                // (hoặc skip Close và xóa file — xem dưới)
                try
                {
                    if (pdfConcat != null) pdfConcat.Close();
                }
                catch (Exception closeEx)
                {
                    Inventec.Common.Logging.LogSystem.Warn("pdfConcat.Close() failed: " + closeEx.Message);
                }

                try { if (outputStream != null) outputStream.Close(); } catch { }

                // Không có page nào → xóa file rỗng/hỏng, thông báo rõ
                if (totalPages == 0)
                {
                    Inventec.Common.Logging.LogSystem.Error(
                        "InsertPage1Optimized produced NO PAGES. Check source/join files. des=" + desFileJoined);
                    try { if (File.Exists(desFileJoined)) File.Delete(desFileJoined); } catch { }
                }

                // Xóa temp files
                if (!string.IsNullOrEmpty(sourceSignedTemp))
                {
                    try { File.Delete(sourceSignedTemp); } catch { }
                }
                foreach (var tmp in signedJoinTemps)
                {
                    try { File.Delete(tmp); } catch { }
                }
            }
        }

        // ==============================================================
        // HELPER: add FILE GỐC, có fallback nếu sign fail
        // ==============================================================
        private static int TryAddSourceFile(
            PdfConcatenate pdfConcat, Stream sourceStream, string sourceFile,
            bool hasSourceSign, long documentId, List<EMR_SIGN> signAlls,
            out string sourceSignedTemp)
        {
            sourceSignedTemp = null;
            bool useFile = !string.IsNullOrEmpty(sourceFile) && File.Exists(sourceFile);
            bool useStream = !useFile && sourceStream != null && sourceStream.CanRead;

            if (!useFile && !useStream)
            {
                Inventec.Common.Logging.LogSystem.Warn(
                    "TryAddSourceFile: no valid source (sourceFile exists="
                    + (!string.IsNullOrEmpty(sourceFile) && File.Exists(sourceFile))
                    + ", sourceStream=" + (sourceStream != null) + ")");
                return 0;
            }

            // Nếu cần sign → thử sign, fail thì fallback về bản gốc
            if (hasSourceSign)
            {
                try
                {
                    sourceSignedTemp = Utils.GenerateTempFileWithin();

                    if (useFile)
                    {
                        using (var reader = new PdfReader(sourceFile))
                            ProcessInsertPatientSign(reader, sourceSignedTemp, documentId, signAlls, "ViewFile");
                    }
                    else
                    {
                        sourceStream.Position = 0;
                        using (var reader = new PdfReader(sourceStream))
                            ProcessInsertPatientSign(reader, sourceSignedTemp, documentId, signAlls, "ViewStream");
                    }

                    // Verify file signed hợp lệ
                    var fi = new FileInfo(sourceSignedTemp);
                    if (!fi.Exists || fi.Length == 0)
                        throw new InvalidOperationException("Signed file is empty");

                    using (var reader = new PdfReader(sourceSignedTemp))
                    {
                        pdfConcat.AddPages(reader);
                        return reader.NumberOfPages;
                    }
                }
                catch (Exception signEx)
                {
                    Inventec.Common.Logging.LogSystem.Warn(
                        "Sign source FAILED (docId=" + documentId
                        + "), fallback to original. Reason: " + signEx.Message);
                    // rơi xuống fallback bên dưới
                }
            }

            // Không sign hoặc sign fail → add bản GỐC
            try
            {
                if (useFile)
                {
                    using (var reader = new PdfReader(sourceFile))
                    {
                        pdfConcat.AddPages(reader);
                        return reader.NumberOfPages;
                    }
                }
                else
                {
                    sourceStream.Position = 0;
                    using (var reader = new PdfReader(sourceStream))
                    {
                        pdfConcat.AddPages(reader);
                        return reader.NumberOfPages;
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(
                    "TryAddSourceFile failed completely: " + ex.Message);
                return 0;
            }
        }

        // ==============================================================
        // HELPER: add từng item trong fileListJoin (PDF hoặc image)
        // ==============================================================
        private static int TryAddJoinItem(
            PdfConcatenate pdfConcat, long docId, string path,
            bool isAddPatientSign, List<EMR_SIGN> signAlls,
            List<string> signedJoinTemps)
        {
            if (string.IsNullOrEmpty(path))
            {
                Inventec.Common.Logging.LogSystem.Warn("Join path null (docId=" + docId + ")");
                return 0;
            }

            try
            {
                string ext = Path.GetExtension(path)?.ToLower();

                if (ext != ".pdf")
                    return AddImageAsPdf(pdfConcat, path, docId);

                return AddPdfItem(pdfConcat, docId, path, isAddPatientSign, signAlls, signedJoinTemps);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(
                    "TryAddJoinItem skipped (docId=" + docId + ", path=" + path + "): " + ex.Message);
                return 0;
            }
        }

        private static int AddImageAsPdf(PdfConcatenate pdfConcat, string path, long docId)
        {
            string tempPdf = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
            try
            {
                using (var imgStream = File.Exists(path)
                        ? (Stream)new FileStream(path, FileMode.Open, FileAccess.Read)
                        : Inventec.Fss.Client.FileDownload.GetFile(path))
                using (var fs = new FileStream(tempPdf, FileMode.Create))
                using (var doc = new iTextSharp.text.Document())
                {
                    PdfWriter.GetInstance(doc, fs);
                    doc.Open();

                    var img = iTextSharp.text.Image.GetInstance(imgStream);
                    img.ScaleToFit(doc.PageSize.Width, doc.PageSize.Height);
                    doc.Add(img);
                    doc.Close();
                }

                using (var reader = new PdfReader(tempPdf))
                {
                    pdfConcat.AddPages(reader);
                    return reader.NumberOfPages;
                }
            }
            finally
            {
                try { if (File.Exists(tempPdf)) File.Delete(tempPdf); } catch { }
            }
        }

        private static int AddPdfItem(
            PdfConcatenate pdfConcat, long docId, string path,
            bool isAddPatientSign, List<EMR_SIGN> signAlls,
            List<string> signedJoinTemps)
        {
            string pdfPath = path;
            bool downloadedTemp = false;

            try
            {
                // Download nếu path là URL/remote
                if (!File.Exists(path))
                {
                    pdfPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
                    using (var stream = Inventec.Fss.Client.FileDownload.GetFile(path))
                    using (var fs = new FileStream(pdfPath, FileMode.Create))
                    {
                        if (stream == null) throw new FileNotFoundException("Cannot download: " + path);
                        stream.CopyTo(fs);
                    }
                    downloadedTemp = true;

                    if (new FileInfo(pdfPath).Length == 0)
                        throw new InvalidOperationException("Downloaded PDF is empty: " + path);
                }

                bool needSign = isAddPatientSign
                    && signAlls != null
                    && signAlls.Any(o => o.IS_SIGN_ELECTRONIC == 1
                                      && o.COOR_X_RECTANGLE > 0
                                      && o.COOR_Y_RECTANGLE > 0
                                      && o.DOCUMENT_ID == docId);

                // Thử sign, fail → fallback về bản gốc
                if (needSign)
                {
                    string signedPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
                    try
                    {
                        using (var reader = new PdfReader(pdfPath))
                            ProcessInsertPatientSign(reader, signedPath, docId, signAlls, "ShowPreview");

                        var fi = new FileInfo(signedPath);
                        if (!fi.Exists || fi.Length == 0)
                            throw new InvalidOperationException("Signed join file empty");

                        using (var reader = new PdfReader(signedPath))
                        {
                            pdfConcat.AddPages(reader);
                            signedJoinTemps.Add(signedPath);
                            return reader.NumberOfPages;
                        }
                    }
                    catch (Exception signEx)
                    {
                        Inventec.Common.Logging.LogSystem.Warn(
                            "Sign join FAILED (docId=" + docId + "), fallback. Reason: " + signEx.Message);
                        try { if (File.Exists(signedPath)) File.Delete(signedPath); } catch { }
                        // rơi xuống fallback không sign
                    }
                }

                // Không sign / sign fail → add bản gốc
                using (var reader = new PdfReader(pdfPath))
                {
                    pdfConcat.AddPages(reader);
                    return reader.NumberOfPages;
                }
            }
            finally
            {
                if (downloadedTemp)
                {
                    try { if (File.Exists(pdfPath)) File.Delete(pdfPath); } catch { }
                }
            }
        }
        /// <summary>Ket qua kiem tra khoa gop ngang trong file, nho theo ID van ban de khong tai lai.</summary>
        private Dictionary<long, bool> mergeColumnKeyCache = new Dictionary<long, bool>();

        /// <summary>
        /// Van ban gop theo MERGE_CODE nay co thuoc kieu GOP NGANG khong.
        /// Nhan dien DUY NHAT bang khoa danh dau {SignLibrary.MergeColumnKey} dat trong mau phieu
        /// (cung kieu voi {SignLibrary.SplitPdfHeaderKey} cua gop doc): mau nao co khoa la tu gop ngang
        /// o moi vien, khong can khai cau hinh. Phai tai file de kiem tra; ket qua nho theo van ban.
        /// </summary>
        private bool IsMergeColumnDocument(V_EMR_DOCUMENT document)
        {
            try
            {
                if (document == null || String.IsNullOrWhiteSpace(document.MERGE_CODE)) return false;
                return HasMergeColumnKeyInFile(document);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
                return false;
            }
        }

        private bool HasMergeColumnKeyInFile(V_EMR_DOCUMENT document)
        {
            bool cached;
            if (mergeColumnKeyCache.TryGetValue(document.ID, out cached)) return cached;

            bool result = false;
            string temp = null;
            try
            {
                if (!String.IsNullOrEmpty(document.LAST_VERSION_URL))
                {
                    var files = GetEmrDocumentFile(document, null, false, false, false);
                    var pdf = files != null ? files.FirstOrDefault(o => o.Extension != null && o.Extension.ToLower().Equals("pdf")) : null;
                    if (pdf != null && !String.IsNullOrEmpty(pdf.Base64Data))
                    {
                        temp = Utils.GenerateTempFileWithin();
                        Utils.ByteToFile(Convert.FromBase64String(pdf.Base64Data), temp);
                        result = Worker.EmrDocumentMergeColumnsWorker.HasMergeColumnKey(temp);
                    }
                }
                Inventec.Common.Logging.LogSystem.Debug(String.Format("MergeColumns key check: documentId={0} typeCode={1} hasKey={2}", document.ID, document.DOCUMENT_TYPE_CODE, result));
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
            finally
            {
                try { if (temp != null && File.Exists(temp)) File.Delete(temp); } catch { }
            }
            mergeColumnKeyCache[document.ID] = result;
            return result;
        }

        /// <summary>
        /// Lay PDF dai dien cho mot nhom van ban cung MERGE_CODE (gop ngang): trong cac van ban da ky
        /// hoan tat cua nhom, lay dung MOT van ban - van ban duoc TAO SAU CUNG (CREATE_TIME lon nhat).
        /// Khong ghep, khong noi trang. Tra ve null neu khong lay duoc.
        /// </summary>
        private byte[] BuildMergeColumnPdfByMergeCode(V_EMR_DOCUMENT representative, out string warning, out string error)
        {
            warning = "";
            error = "";
            try
            {
                CommonParam paramCommon = new CommonParam();
                EmrDocumentViewFilter filter = new EmrDocumentViewFilter();
                filter.MERGE_CODE__EXACT = representative.MERGE_CODE;
                if (chkSTORE_CODE.Checked && lstTreatmentID_Treatment != null && lstTreatmentID_Treatment.Count > 0)
                    filter.TREATMENT_IDs = lstTreatmentID_Treatment;
                else
                    filter.TREATMENT_ID = representative.TREATMENT_ID;
                filter.IS_DELETE = false;
                filter.HAS_REJECTER = false;
                filter.HAS_NEXT_SIGNER_OR_NOT_SIGNERS = false;   //chi lay van ban da ky hoan tat
                filter.ORDER_FIELD = "CREATE_TIME";
                filter.ORDER_DIRECTION = "ASC";

                List<V_EMR_DOCUMENT> documents = new BackendAdapter(paramCommon).Get<List<V_EMR_DOCUMENT>>(
                    HIS.Desktop.Plugins.EmrDocument.EmrRequestUriStore.EMR_DOCUMENT_GET_VIEW, ApiConsumers.EmrConsumer, filter, paramCommon);

                Inventec.Common.Logging.LogSystem.Debug(String.Format("MergeColumns by MERGE_CODE={0}: {1} van ban da ky hoan tat",
                    representative.MERGE_CODE, documents != null ? documents.Count : 0));

                if (documents == null || documents.Count == 0)
                {
                    error = "Chưa có văn bản nào đã ký hoàn tất trong nhóm gộp này.";
                    return null;
                }

                //Lay van ban duoc TAO SAU CUNG trong nhom (CREATE_TIME lon nhat) - khong dung DOCUMENT_TIME
                //(gio nhan dinh) vi thu tu tao van ban moi phan anh dung ban moi nhat EMR gui sang.
                V_EMR_DOCUMENT newest = documents.OrderBy(o => o.CREATE_TIME).Last();

                int opt = 0; int.TryParse(Config.ConfigKey.PrintUsingWatermark, out opt);
                bool showWatermark = (opt == 1);
                var files = GetEmrDocumentFile(null, new List<long> { newest.ID }, false, chkAddPatientSign.Checked, showWatermark);
                var pdfFile = files != null ? files.FirstOrDefault(o => o.Extension != null && o.Extension.ToLower().Equals("pdf")) : null;
                if (pdfFile == null || String.IsNullOrEmpty(pdfFile.Base64Data))
                {
                    error = ResourceMessage.KhongLayDuocFile;
                    return null;
                }
                return Convert.FromBase64String(pdfFile.Base64Data);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
                error = "Không gộp được văn bản. Vui lòng kiểm tra lại hoặc liên hệ quản trị hệ thống.";
                return null;
            }
        }

        /// <summary>
        /// In cac nhom van ban gop NGANG: moi dong dai dien (mot MERGE_CODE) -> van ban MOI NHAT da ky hoan tat cua nhom do; nhieu dong -> noi tiep cac nhom.
        /// </summary>
        private void PrintMergeColumnGroups(List<EmrDocumentADO> representatives)
        {
            string output = Utils.GenerateTempFileWithin();
            List<string> pageFiles = new List<string>();
            try
            {
                List<string> warnings = new List<string>();
                foreach (var representative in representatives.OrderBy(o => o.CUSTOM_NUM_ORDER))
                {
                    string warning, error;
                    byte[] merged = BuildMergeColumnPdfByMergeCode(representative, out warning, out error);
                    if (merged == null)
                    {
                        warnings.Add(String.Format("{0}: {1}", representative.DOCUMENT_NAME, error));
                        continue;
                    }
                    if (!String.IsNullOrWhiteSpace(warning)) warnings.Add(String.Format("{0}: {1}", representative.DOCUMENT_NAME, warning));

                    string page = Utils.GenerateTempFileWithin();
                    Utils.ByteToFile(merged, page);
                    pageFiles.Add(page);
                }

                if (pageFiles.Count == 0)
                {
                    WaitingManager.Hide();
                    DevExpress.XtraEditors.XtraMessageBox.Show(warnings.Count > 0 ? String.Join("\n", warnings) : ResourceMessage.KhongLayDuocFile, Resources.ResourceMessage.ThongBao, System.Windows.Forms.MessageBoxButtons.OK);
                    return;
                }

                using (Stream outStream = File.Open(output, FileMode.Create, FileAccess.ReadWrite, FileShare.ReadWrite))
                {
                    var concat = new iTextSharp.text.pdf.PdfConcatenate(outStream);
                    foreach (string page in pageFiles)
                    {
                        var reader = new iTextSharp.text.pdf.PdfReader(page);
                        concat.AddPages(reader);
                        reader.Close();
                    }
                    concat.Close();
                }

                Inventec.Common.DocumentViewer.Template.frmPdfViewer viewer = new Inventec.Common.DocumentViewer.Template.frmPdfViewer(output);
                viewer.Text = "In";
                WaitingManager.Hide();

                foreach (var item in representatives)
                {
                    string message = "In văn bản gộp ngang. MERGE_CODE: " + item.MERGE_CODE + ". DOCUMENT_NAME: " + item.DOCUMENT_NAME + ". TREATMENT_CODE: " + item.TREATMENT_CODE + ". Thời gian: " + Inventec.Common.DateTime.Convert.SystemDateTimeToTimeSeparateString(DateTime.Now) + ". Người in: " + Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginName();
                    His.EventLog.Logger.Log(GlobalVariables.APPLICATION_CODE, Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginName(), message, Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginAddress());
                }

                if (warnings.Count > 0)
                    DevExpress.XtraEditors.XtraMessageBox.Show(String.Join("\n", warnings), Resources.ResourceMessage.ThongBao, System.Windows.Forms.MessageBoxButtons.OK);

                viewer.ShowDialog();
            }
            catch (Exception ex)
            {
                WaitingManager.Hide();
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            finally
            {
                foreach (string page in pageFiles) { try { if (File.Exists(page)) File.Delete(page); } catch { } }
                try { if (File.Exists(output)) File.Delete(output); } catch { }
            }
        }

        private void btnPrint_Click(object sender, EventArgs e)
        {
            try
            {
                if (!Config.ConfigKey.IsHasConnectionEmr)
                    return;

                Inventec.Common.Logging.LogSystem.Info("btnPrint_Click Begin");
                WaitingManager.Show();
                listDataTrueStatic = listDataTrue;

                IsMergeDocument = (chkMergeDoc.Checked || chkMerge.Checked) && !IsStatusDaHuy();

                //Dang o che do "Hien thi van ban gop" va cac dong da chon thuoc ma loai GOP NGANG
                //-> moi dong dai dien mot MERGE_CODE: gop ngang tat ca van ban cung ma roi in
                if (IsMergeDocument && this.listDataTrue != null && this.listDataTrue.Any(o => IsMergeColumnDocument(o)))
                {
                    if (this.listDataTrue.Any(o => !IsMergeColumnDocument(o)))
                    {
                        WaitingManager.Hide();
                        DevExpress.XtraEditors.XtraMessageBox.Show("Đang chọn lẫn văn bản gộp ngang với văn bản khác. Vui lòng in riêng từng loại.", Resources.ResourceMessage.ThongBao, System.Windows.Forms.MessageBoxButtons.OK);
                        return;
                    }
                    PrintMergeColumnGroups(this.listDataTrue);
                    return;
                }

                if (IsMergeDocument)
                {
                    loadDictionary();

                    Dictionary<long, string> lstURL = new Dictionary<long, string>();
                    long key = 0;
                    foreach (var item in this.listDataTrue)
                    {
                        if (!string.IsNullOrEmpty(DicoutPdfFile[item.ID]))
                        {
                            lstURL.Add(item.ID, DicoutPdfFile[item.ID]);
                        }
                        if (lstURL.ContainsKey(item.ID) == false)
                        {
                            lstURL.Add(item.ID, item.LAST_VERSION_URL);
                        }
                    }
                    CommonParam param1 = new CommonParam();
                    List<EMR_SIGN> apiResultEmrSign = null;
                    List<Task> list = new List<Task>();
                    list.Add(Task.Run(delegate
                    {
                        EmrAttachmentFilter filterAttachment = new EmrAttachmentFilter();
                        filterAttachment.DOCUMENT_IDs = this.listDataTrue.Select(o => o.ID).ToList();
                        filterAttachment.ORDER_DIRECTION = "DESC";
                        filterAttachment.ORDER_FIELD = "ID";
                        List<EMR_ATTACHMENT> apiResultAttachment = new BackendAdapter(param1).Get<List<EMR_ATTACHMENT>>("api/EmrAttachment/Get", ApiConsumers.EmrConsumer, filterAttachment, param1);
                        if (apiResultAttachment != null && apiResultAttachment.Count > 0)
                        {
                            Dictionary<long, string> lstURLTmp = new Dictionary<long, string>();
                            foreach (var item in lstURL)
                            {
                                lstURLTmp.Add(item.Key, item.Value);
                                foreach (var itemAttachment in apiResultAttachment)
                                {
                                    if (itemAttachment.DOCUMENT_ID == item.Key)
                                    {
                                        long a = itemAttachment.ID + 999999999999999;
                                        if (lstURLTmp.ContainsKey(a) == false)
                                        {
                                            lstURLTmp.Add(a, itemAttachment.URL);
                                        }
                                        if (DicoutPdfFile.ContainsKey(a) == false)
                                        {
                                            DicoutPdfFile.Add(a, "");
                                        }
                                    }
                                }
                            }
                            lstURL = lstURLTmp;
                        }
                    }));
                    list.Add(Task.Run(delegate
                    {
                        EmrSignViewFilter val2 = new EmrSignViewFilter();
                        val2.PATIENT_CODE__EXACT = this.listDataTrue.FirstOrDefault().PATIENT_CODE;
                        apiResultEmrSign = ((AdapterBase)new BackendAdapter(param1)).Get<List<EMR_SIGN>>("api/EmrSign/Get", ApiConsumers.EmrConsumer, val2, param1);
                    }));
                    Task.WaitAll(list.ToArray());
                    Inventec.Common.Logging.LogSystem.Info(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => lstURL), lstURL));


                    string output = Utils.GenerateTempFileWithin();
                    if (lstURL != null && lstURL.Count > 0)
                    {
                        key = lstURL.Keys.FirstOrDefault();
                        MemoryStream streamSource = null;
                        string streamSourceStr = null;
                        if (!string.IsNullOrEmpty(DicoutPdfFile[key]))
                        {
                            Inventec.Common.Logging.LogSystem.Info("nhận string");
                            streamSourceStr = DicoutPdfFile[key];
                        }
                        else
                        {
                            Inventec.Common.Logging.LogSystem.Info("nhận MemoryStream");
                            string filePath = lstURL.Values.FirstOrDefault();
                            if (File.Exists(filePath))
                            {
                                using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                                {
                                    stream.Position = 0;
                                    streamSource = new MemoryStream();
                                    stream.CopyTo(streamSource);
                                }
                            }
                            else
                            {
                                streamSource = Inventec.Fss.Client.FileDownload.GetFile(filePath);
                                streamSource.Position = 0;
                            }
                        }

                        Dictionary<long, string> lst = new Dictionary<long, string>();
                        int dem = 0;
                        foreach (var item in lstURL)
                        {
                            if (dem != 0)
                            {
                                if (lst.ContainsKey(item.Key) == false)
                                {
                                    lst.Add(item.Key, item.Value);
                                }
                            }
                            dem++;
                        }
                        listDataTrueStatic = listDataTrue;
                        if (lst != null && lst.Count > 0)
                        {
                            InsertPage1Optimized(streamSource, streamSourceStr, lst, output, apiResultEmrSign, lstURL.Keys.FirstOrDefault(), chkAddPatientSign.Checked);
                        }
                        else
                        {
                            InsertPageOne(streamSource, streamSourceStr, output, apiResultEmrSign, key);
                        }

                        Inventec.Common.Logging.LogSystem.Warn("output: " + output);

                        Inventec.Common.Logging.LogSystem.Info("url: " + Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => lstURL), lstURL));

                        Inventec.Common.DocumentViewer.Template.frmPdfViewer DocumentView = new Inventec.Common.DocumentViewer.Template.frmPdfViewer(output);

                        DocumentView.Text = "In";
                        Inventec.Common.Logging.LogSystem.Info("btnPrint_Click end");
                        WaitingManager.Hide();

                        foreach (var item in this.listDataTrue)
                        {
                            string message = "In chi tiết bệnh án. DOCUMENT_CODE: " + item.DOCUMENT_CODE + ". DOCUMENT_NAME: " + item.DOCUMENT_NAME + ". TREATMENT_CODE: " + item.TREATMENT_CODE + ". PATIENT_NAME: " + item.VIR_PATIENT_NAME + ". Thời gian xem: " + Inventec.Common.DateTime.Convert.SystemDateTimeToTimeSeparateString(DateTime.Now) + ". Người xem: " + Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginName();
                            His.EventLog.Logger.Log(GlobalVariables.APPLICATION_CODE, Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginName(), message, Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginAddress());
                        }

                        DocumentView.ShowDialog();
                    }
                    else
                    {
                        Inventec.Common.Logging.LogSystem.Info("btnPrint_Click end");
                        WaitingManager.Hide();
                        MessageManager.Show(ResourceMessage.KhongLayDuocFile);
                    }

                    try
                    {
                        if (File.Exists(output))
                        {
                            File.Delete(output);
                        }
                    }
                    catch (Exception)
                    {

                    }
                }
                else
                {
                    int opt = 0; int.TryParse(Config.ConfigKey.PrintUsingWatermark, out opt);
                    bool showWatermark = (opt == 1);
                    var documents = GetEmrDocumentFile(null, listDataTrue.Select(o => o.ID).ToList(), chkDowloadGroup.Checked, chkAddPatientSign.Checked, showWatermark);

                    string output = Utils.GenerateTempFileWithin();
                    if (documents != null && documents.Count > 0)
                    {
                        documents = documents.OrderBy(a => listDataTrue.OrderByDescending(o => o.NUM_ORDER).OrderBy(o => o.CUSTOM_NUM_ORDER).ToList().FindIndex(o => o.ID == a.DocumentId)).ToList();
                        List<string> joinStreams = new List<string>();

                        List<MemoryStream> documentData = new List<MemoryStream>();
                        foreach (var item in documents)
                        {
                            if (item.Extension.ToLower().Equals("pdf"))
                            {
                                string pdfAddFile = Utils.GenerateTempFileWithin();
                                Utils.ByteToFile(Utils.StreamToByte(new MemoryStream(Convert.FromBase64String(item.Base64Data))), pdfAddFile);
                                joinStreams.Add(pdfAddFile);
                            }
                        }

                        Stream currentStream = File.Open(output, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite);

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

                        foreach (var file in joinStreams)
                        {
                            try
                            {
                                File.Delete(file);
                            }
                            catch { }
                        }

                        Inventec.Common.DocumentViewer.Template.frmPdfViewer DocumentView = new Inventec.Common.DocumentViewer.Template.frmPdfViewer(output);

                        DocumentView.Text = "In";
                        Inventec.Common.Logging.LogSystem.Info("btnPrint_Click end");
                        WaitingManager.Hide();

                        foreach (var item in this.listDataTrue)
                        {
                            string message = "In chi tiết bệnh án. DOCUMENT_CODE: " + item.DOCUMENT_CODE + ". DOCUMENT_NAME: " + item.DOCUMENT_NAME + ". TREATMENT_CODE: " + item.TREATMENT_CODE + ". PATIENT_NAME: " + item.VIR_PATIENT_NAME + ". Thời gian xem: " + Inventec.Common.DateTime.Convert.SystemDateTimeToTimeSeparateString(DateTime.Now) + ". Người xem: " + Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginName();
                            His.EventLog.Logger.Log(GlobalVariables.APPLICATION_CODE, Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginName(), message, Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginAddress());
                        }

                        DocumentView.ShowDialog();
                    }
                    else
                    {
                        Inventec.Common.Logging.LogSystem.Info("btnPrint_Click end");
                        WaitingManager.Hide();
                        MessageManager.Show(ResourceMessage.KhongLayDuocFile);
                    }

                    try
                    {
                        if (File.Exists(output))
                        {
                            File.Delete(output);
                        }
                    }
                    catch (Exception)
                    {

                    }
                }
            }
            catch (Exception ex)
            {
                this.panel1.Controls.Clear();
                this.panel1 = new Panel();
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void btnFirst_Click(object sender, EventArgs e)
        {
            try
            {
                var rowEmrDocumentData = this.lstDataPage.FirstOrDefault();
                if (rowEmrDocumentData != null && rowEmrDocumentData.ID > 0)
                {
                    WaitingManager.Show();
                    LoadPdf(rowEmrDocumentData);
                    WaitingManager.Hide();
                    currentPage = 0;

                    this.btnNext.Enabled = true;
                    this.btnLast.Enabled = true;
                    this.btnFirst.Enabled = false;
                    this.btnPrevious.Enabled = false;
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void btnLast_Click(object sender, EventArgs e)
        {
            try
            {
                var rowEmrDocumentData = this.lstDataPage.LastOrDefault();
                if (rowEmrDocumentData != null && rowEmrDocumentData.ID > 0)
                {
                    WaitingManager.Show();
                    LoadPdf(rowEmrDocumentData);
                    WaitingManager.Hide();
                    currentPage = this.lstDataPage.IndexOf(rowEmrDocumentData);
                    this.btnFirst.Enabled = true;
                    this.btnPrevious.Enabled = true;
                    this.btnNext.Enabled = false;
                    this.btnLast.Enabled = false;
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void btnNext_Click(object sender, EventArgs e)
        {
            try
            {
                if (this.lstDataPage != null && this.lstDataPage.Count > 0)
                {

                    if (this.lstDataPage[currentPage] != null && this.lstDataPage[currentPage].ID > 0)
                    {
                        currentPage++;
                        WaitingManager.Show();
                        LoadPdf(this.lstDataPage[currentPage]);
                        WaitingManager.Hide();

                        if (currentPage > 0)
                        {
                            this.btnFirst.Enabled = true;
                            this.btnPrevious.Enabled = true;
                        }
                        else if (currentPage < lstDataPage.Count - 1)
                        {
                            this.btnNext.Enabled = true;
                            this.btnLast.Enabled = true;
                        }
                        else if (currentPage == 0)
                        {
                            this.btnFirst.Enabled = false;
                            this.btnPrevious.Enabled = false;
                        }
                        else if (currentPage == lstDataPage.Count - 1)
                        {
                            this.btnNext.Enabled = false;
                            this.btnLast.Enabled = false;
                        }
                        Inventec.Common.Logging.LogSystem.Info("lstDataPage.Count - 1: " + (lstDataPage.Count - 1) + "currentPage: " + currentPage);
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void btnPrevious_Click(object sender, EventArgs e)
        {
            try
            {
                if (this.lstDataPage != null && this.lstDataPage.Count > 0)
                {
                    currentPage--;
                    if (this.lstDataPage[currentPage] != null && this.lstDataPage[currentPage].ID > 0)
                    {
                        WaitingManager.Show();
                        LoadPdf(this.lstDataPage[currentPage]);
                        WaitingManager.Hide();

                        if (currentPage > 0)
                        {
                            this.btnFirst.Enabled = true;
                            this.btnPrevious.Enabled = true;
                        }
                        else if (currentPage < lstDataPage.Count - 1)
                        {
                            this.btnNext.Enabled = true;
                            this.btnLast.Enabled = true;
                        }
                        else if (currentPage == 0)
                        {
                            this.btnFirst.Enabled = false;
                            this.btnPrevious.Enabled = false;
                        }
                        else if (currentPage == lstDataPage.Count - 1)
                        {
                            this.btnNext.Enabled = false;
                            this.btnLast.Enabled = false;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void pictureEdit1_Click(object sender, EventArgs e)
        {
            try
            {
                if (pictureEdit1.Image == imageCheck.Images[0] || pictureEdit1.Image == imageCheck.Images[1])
                {
                    pictureEdit1.Image = imageCheck.Images[2];
                }
                else if (pictureEdit1.Image == imageCheck.Images[2])
                {
                    pictureEdit1.Image = imageCheck.Images[0];
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void pictureEdit1_EditValueChanged(object sender, EventArgs e)
        {
            try
            {
                Inventec.Common.Logging.LogSystem.Debug("pictureEdit1_EditValueChanged");
                if (pictureEdit1.Image == imageCheck.Images[0])
                {
                    checkColumn = false;
                    if (this.listData != null && this.listData.Where(o => o.IsChecked == false && o.ID > 0).Count() != this.listData.Where(o => o.ID > 0).Count())
                    {
                        treeListDocument.UncheckAll();
                    }
                }
                else if (pictureEdit1.Image == imageCheck.Images[2])
                {
                    checkColumn = true;
                    if (this.listData != null && this.listData.Where(o => o.IsChecked == true && o.ID > 0).Count() != this.listData.Where(o => o.ID > 0).Count())
                    {
                        treeListDocument.CheckAll();
                    }
                }
                if (this.listData != null && (pictureEdit1.Image == imageCheck.Images[0] || pictureEdit1.Image == imageCheck.Images[2]))
                {
                    foreach (var item in this.listData)
                    {
                        item.IsChecked = checkColumn;
                    }
                }
                listDataTrue = new List<EmrDocumentADO>();
                if (this.listData != null && this.listData.Count > 0)
                {
                    listDataTrue = this.listData.Where(o => o.IsChecked == true && o.ID > 0).OrderBy(p => p.CUSTOM_NUM_ORDER).ToList();
                }
                if (listDataTrue != null && listDataTrue.Count > 0)
                {
                    this.btnPrint.Enabled = controlAcs != null && controlAcs.FirstOrDefault(o => o.CONTROL_CODE == "EMR000002") != null;
                    this.btnDownload.Enabled = controlAcs != null && controlAcs.FirstOrDefault(o => o.CONTROL_CODE == "EMR000003") != null;
                    this.btnHomeRelativeSign.Enabled = true;
                    this.btnPatientSign.Enabled = true;
                }
                else
                {
                    this.btnHomeRelativeSign.Enabled = false;
                    this.btnPatientSign.Enabled = false;
                    this.btnPrint.Enabled = false;
                    this.btnDownload.Enabled = false;
                }
                SetStateButtonDelete();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        /// <summary>
        /// load dữ liệu DicoutPdfFile
        /// </summary>
        private void loadDictionary()
        {
            try
            {
                Inventec.Common.Logging.LogSystem.Debug(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => outPdfFile), outPdfFile));
                DicoutPdfFile = new Dictionary<long, string>();
                foreach (var item in lstDataPage)
                {
                    outPdfFile = "";
                    if (chkMergeDoc.Checked && !String.IsNullOrEmpty(item.MERGE_CODE))
                    {
                        if (String.IsNullOrEmpty(outPdfFile))
                        {
                            string strDTI = String.Format("{0}|{1}|{2}|{3}|{4}|{5}", ConfigSystems.URI_API_ACS, ConfigSystems.URI_API_EMR, ConfigSystems.URI_API_FSS, Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetTokenData().TokenCode, Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginName(), Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetUserName());
                            DocumentManager documentManager = new DocumentManager(strDTI);
                            var uc = documentManager.GetUcDocumentMerge((item.ORIGINAL_HIGH ?? 0), item.TREATMENT_CODE, item.MERGE_CODE, ref outPdfFile);
                        }

                        if (DicoutPdfFile.ContainsKey(item.ID) == false)
                        {
                            DicoutPdfFile.Add(item.ID, outPdfFile);
                        }
                    }
                    else
                    {
                        if (DicoutPdfFile.ContainsKey(item.ID) == false)
                        {
                            DicoutPdfFile.Add(item.ID, outPdfFile);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void btnDownload_Click(object sender, EventArgs e)
        {
            try
            {
                if (!Config.ConfigKey.IsHasConnectionEmr)
                    return;
                //Send Message Reason
                FrmReason frm = new FrmReason((HIS.Desktop.Common.DelegateReturnSuccess)Reload, this.listDataTrue);
                frm.ShowDialog();

                if (checkreason == false)
                {
                    return;
                }

                OpenFileDialog openFolder = new OpenFileDialog();
                openFolder.ValidateNames = false;
                openFolder.CheckFileExists = false;
                openFolder.CheckPathExists = true;
                openFolder.FileName = "Folder Selection.";

                if (openFolder.ShowDialog() == DialogResult.OK)
                {
                    IsMergeDocument = (chkMergeDoc.Checked || chkMerge.Checked) && !IsStatusDaHuy();
                    if (IsMergeDocument)
                    {
                        loadDictionary();
                        string directoryPath = Path.GetDirectoryName(openFolder.FileName) + @"\" + listDataTrue.FirstOrDefault().TREATMENT_CODE + "_" + listDataTrue.FirstOrDefault().VIR_PATIENT_NAME;
                        if (!System.IO.Directory.Exists(directoryPath))
                        {
                            System.IO.Directory.CreateDirectory(directoryPath);
                        }

                        int count = 0;
                        int totalList = listDataTrue.Count;
                        string filePath = "";
                        Dictionary<long, string> lstURL = new Dictionary<long, string>();
                        Dictionary<long, string> lstURLJSON = new Dictionary<long, string>();
                        Dictionary<long, string> lstURLXML = new Dictionary<long, string>();

                        long key = 0;
                        foreach (var item in this.listDataTrue)
                        {
                            if (!string.IsNullOrEmpty(DicoutPdfFile[item.ID])) lstURL.Add(item.ID, DicoutPdfFile[item.ID]);

                            if (!lstURL.ContainsKey(item.ID)) lstURL.Add(item.ID, item.LAST_VERSION_URL);

                            if (!lstURLJSON.ContainsKey(item.ID)) lstURLJSON.Add(item.ID, item.LAST_XML_VERSION_URL);

                            if (!lstURLXML.ContainsKey(item.ID)) lstURLXML.Add(item.ID, item.LAST_JSON_VERSION_URL);
                        }

                        CommonParam param1 = new CommonParam();
                        List<EMR_SIGN> apiResultEmrSign = null;
                        List<EMR_ATTACHMENT> apiResultAttachment = null;
                        List<Task> list = new List<Task>();
                        list.Add(Task.Run(delegate
                        {
                            EmrAttachmentFilter filterAttachment = new EmrAttachmentFilter();
                            filterAttachment.DOCUMENT_IDs = this.listDataTrue.Select(o => o.ID).ToList();
                            filterAttachment.ORDER_DIRECTION = "DESC";
                            filterAttachment.ORDER_FIELD = "ID";
                            apiResultAttachment = new BackendAdapter(param1).Get<List<EMR_ATTACHMENT>>("api/EmrAttachment/Get", ApiConsumers.EmrConsumer, filterAttachment, param1);
                            if (apiResultAttachment != null && apiResultAttachment.Count > 0)
                            {
                                Dictionary<long, string> lstURLTmp = new Dictionary<long, string>();
                                foreach (var item in lstURL)
                                {
                                    lstURLTmp.Add(item.Key, item.Value);
                                    foreach (var itemAttachment in apiResultAttachment)
                                    {
                                        if (itemAttachment.DOCUMENT_ID == item.Key)
                                        {
                                            long a = itemAttachment.ID + 999999999999999;
                                            if (lstURLTmp.ContainsKey(a) == false)
                                            {
                                                lstURLTmp.Add(a, itemAttachment.URL);
                                            }
                                            if (DicoutPdfFile.ContainsKey(a) == false)
                                            {
                                                DicoutPdfFile.Add(a, "");
                                            }
                                        }
                                    }
                                }
                                lstURL = lstURLTmp;
                            }
                        }));
                        if (chkAddPatientSign.Checked)
                        {
                            list.Add(Task.Run(delegate
                            {
                                EmrSignViewFilter val2 = new EmrSignViewFilter();
                                val2.PATIENT_CODE__EXACT = this.listDataTrue.FirstOrDefault().PATIENT_CODE;
                                apiResultEmrSign = ((AdapterBase)new BackendAdapter(param1)).Get<List<EMR_SIGN>>("api/EmrSign/Get", ApiConsumers.EmrConsumer, val2, param1);
                            }));
                        }
                        Task.WaitAll(list.ToArray());
                        Inventec.Common.Logging.LogSystem.Info(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => lstURL), lstURL));

                        if (chkDowloadGroup.Checked)
                        {
                            string output = Utils.GenerateTempFileWithin();
                            if (lstURL != null && lstURL.Count > 0)
                            {
                                filePath = directoryPath + @"\" + listDataTrue.FirstOrDefault().TREATMENT_CODE + "_" + listDataTrue.FirstOrDefault().VIR_PATIENT_NAME + "_" + Inventec.Common.DateTime.Convert.SystemDateTimeToTimeNumber(DateTime.Now) + ".pdf";
                                key = lstURL.Keys.FirstOrDefault();
                                MemoryStream streamSource = null;
                                string streamSourceStr = null;

                                if (!string.IsNullOrEmpty(DicoutPdfFile[key]))
                                {
                                    Inventec.Common.Logging.LogSystem.Info("nhận string");
                                    streamSourceStr = DicoutPdfFile[key];
                                }
                                else
                                {
                                    Inventec.Common.Logging.LogSystem.Info("nhận MemoryStream");
                                    if (File.Exists(lstURL.Values.FirstOrDefault()))
                                    {
                                        using (var stream = new FileStream(lstURL.Values.FirstOrDefault(), FileMode.Open, FileAccess.Read, FileShare.Read))
                                        {
                                            stream.Position = 0;
                                            streamSource = new MemoryStream();
                                            stream.CopyTo(streamSource);
                                        }
                                    }
                                    else
                                    {
                                        streamSource = Inventec.Fss.Client.FileDownload.GetFile(lstURL.Values.FirstOrDefault());
                                        streamSource.Position = 0;
                                    }
                                }

                                Dictionary<long, string> lst = new Dictionary<long, string>();
                                int dem = 0;
                                foreach (var item in lstURL)
                                {
                                    if (dem != 0)
                                    {
                                        if (lst.ContainsKey(item.Key) == false)
                                        {
                                            lst.Add(item.Key, item.Value);
                                        }
                                    }
                                    dem++;
                                }
                                listDataTrueStatic = listDataTrue;

                                if (lst != null && lst.Count > 0)
                                {
                                    InsertPage1Optimized(streamSource, streamSourceStr, lst, filePath, apiResultEmrSign, lstURL.Keys.FirstOrDefault(), chkAddPatientSign.Checked);
                                }
                                else
                                {
                                    InsertPageOne(streamSource, streamSourceStr, filePath, apiResultEmrSign, key);
                                }

                                Inventec.Common.Logging.LogSystem.Warn("filePath: " + filePath);
                            }
                            if (lstURLJSON != null && lstURLJSON.Count > 0)
                            {
                                foreach (var item in lstURLJSON)
                                {
                                    if (string.IsNullOrEmpty(item.Value))
                                        continue;
                                    filePath = directoryPath + @"\" + listDataTrue.FirstOrDefault().TREATMENT_CODE + "_" + listDataTrue.FirstOrDefault().VIR_PATIENT_NAME + "_" + Inventec.Common.DateTime.Convert.SystemDateTimeToTimeNumber(DateTime.Now) + ".json";
                                    using (MemoryStream streamSource = Inventec.Fss.Client.FileDownload.GetFile(item.Value))
                                    {
                                        streamSource.Position = 0;
                                        using (Stream saveFile = File.Open(filePath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite))
                                        {
                                            streamSource.CopyTo(saveFile);
                                        }
                                    }
                                }
                            }
                            if (lstURLXML != null && lstURLXML.Count > 0)
                            {
                                foreach (var item in lstURLXML)
                                {
                                    if (string.IsNullOrEmpty(item.Value))
                                        continue;
                                    filePath = directoryPath + @"\" + listDataTrue.FirstOrDefault().TREATMENT_CODE + "_" + listDataTrue.FirstOrDefault().VIR_PATIENT_NAME + "_" + Inventec.Common.DateTime.Convert.SystemDateTimeToTimeNumber(DateTime.Now) + ".xml";
                                    using (MemoryStream streamSource = Inventec.Fss.Client.FileDownload.GetFile(item.Value))
                                    {
                                        streamSource.Position = 0;
                                        using (Stream saveFile = File.Open(filePath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite))
                                        {
                                            streamSource.CopyTo(saveFile);
                                        }
                                    }
                                }

                            }
                            if (lstURL == null || lstURL.Count() == 0)
                            {
                                MessageManager.Show(ResourceMessage.KhongLayDuocFile);
                            }


                        }
                        else
                        {
                            listDataTrueStatic = listDataTrue;
                            foreach (var item in listDataTrue)
                            {
                                if (!lstURL.ContainsKey(item.ID))
                                    return;
                                string documentName = null;
                                if (!string.IsNullOrEmpty(item.DOCUMENT_NAME))
                                {
                                    //loại bỏ các ký tự đặc biệt: \/:*?"<>|
                                    var charsToRemove = Path.GetInvalidPathChars();
                                    documentName = string.Join("", item.DOCUMENT_NAME.Split(Path.GetInvalidFileNameChars()));
                                }
                                else
                                {
                                    documentName = item.DOCUMENT_NAME;
                                }

                                var versionURL = lstURL[item.ID];
                                var versionJSON = lstURLJSON[item.ID];
                                var versionXML = lstURLXML[item.ID];
                                List<string> attachmentURLs = null;
                                var attachment = apiResultAttachment.Where(o => o.DOCUMENT_ID == item.ID);
                                if (attachment != null)
                                {
                                    attachmentURLs = new List<string>();
                                    foreach (var att in attachment)
                                    {
                                        if (lstURL.ContainsKey(att.ID + 999999999999999))
                                            attachmentURLs.Add(att.URL);
                                    }
                                }

                                if (!string.IsNullOrEmpty(versionURL))
                                {
                                    filePath = directoryPath + @"\" + item.CUSTOM_NUM_ORDER + "_" + documentName + ".pdf";
                                    if (File.Exists(versionURL))
                                    {
                                        using (var streamSource = new FileStream(versionURL, FileMode.Open, FileAccess.Read, FileShare.Read))
                                        {
                                            streamSource.Position = 0;
                                            //MemoryStream stream = new MemoryStream();
                                            //streamSource.CopyTo(stream);
                                            InsertPageOne(streamSource, null, filePath, apiResultEmrSign, item.ID);
                                        }
                                    }
                                    else
                                    {
                                        MemoryStream streamSource = null;
                                        Inventec.Common.Logging.LogSystem.Info("nhận MemoryStream");
                                        Inventec.Common.Logging.LogSystem.Info("versionURL: " + versionURL);
                                        Inventec.Common.Logging.LogSystem.Info("versionURL filePath: " + filePath);
                                        streamSource = Inventec.Fss.Client.FileDownload.GetFile(versionURL);
                                        streamSource.Position = 0;
                                        InsertPageOne(streamSource, null, filePath, apiResultEmrSign, item.ID);
                                        if (attachmentURLs != null && attachmentURLs.Count > 0)
                                        {
                                            count = 1;
                                            foreach (var aURL in attachmentURLs)
                                            {
                                                filePath = directoryPath + @"\" + item.CUSTOM_NUM_ORDER + "_" + documentName + "_Đính kèm_" + count + aURL.Substring(aURL.LastIndexOf("."));
                                                streamSource = Inventec.Fss.Client.FileDownload.GetFile(aURL);
                                                streamSource.Position = 0;
                                                InsertPageOne(streamSource, null, filePath, null, 0);
                                            }
                                        }

                                    }

                                }
                                if (!string.IsNullOrEmpty(versionJSON))
                                {
                                    filePath = directoryPath + @"\" + item.CUSTOM_NUM_ORDER + "_" + documentName + ".json";
                                    using (MemoryStream streamSource = Inventec.Fss.Client.FileDownload.GetFile(versionJSON))
                                    {
                                        streamSource.Position = 0;
                                        using (Stream saveFile = File.Open(filePath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite))
                                        {
                                            streamSource.CopyTo(saveFile);
                                        }
                                    }

                                }
                                if (!string.IsNullOrEmpty(versionXML))
                                {
                                    filePath = directoryPath + @"\" + item.CUSTOM_NUM_ORDER + "_" + documentName + ".xml";
                                    using (MemoryStream streamSource = Inventec.Fss.Client.FileDownload.GetFile(versionXML))
                                    {
                                        streamSource.Position = 0;
                                        using (Stream saveFile = File.Open(filePath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite))
                                        {
                                            streamSource.CopyTo(saveFile);
                                        }
                                    }
                                }

                            }
                        }
                    }
                    //xử lý download không có quyền đọc file
                    else
                    {
                        // Xác định showWatermark dựa vào config và trạng thái ký
                        int opt = 0;
                        int.TryParse(Config.ConfigKey.PrintUsingWatermark, out opt);
                        bool showWatermark = false;

                        bool isSigned = chkAddPatientSign.Checked; // file đã ký
                        Inventec.Common.Logging.LogSystem.Info(
    String.Format("[Download] isSigned={0}, chkAddPatientSign.Checked={1}, Config.PrintUsingWatermark={2}",
                  isSigned, chkAddPatientSign.Checked, opt));

                        if (!isSigned)
                        {
                            // Chỉ chèn watermark khi chưa ký
                            if (opt == 1)
                                showWatermark = true; // watermark khi in/view/download
                            else if (opt == 2)
                                showWatermark = false; // chỉ view watermark
                        }
                        else
                        {
                            showWatermark = false; // file đã ký, không thao tác watermark
                        }
                        Inventec.Common.Logging.LogSystem.Info(
    String.Format("[Download] showWatermark={0}, NumberOfDocumentsToFetch={1}",
                  showWatermark, listDataTrue.Count));
                        // Duong tai tu FSS (EMR.DOWNLOAD_FILE_OPTION=1) client tu ve chu ky BN va can
                        // PATIENT_SIGNATURE_DISPLAY_TYPE cua van ban -> phai gan nhu cac nhanh in/xem.
                        listDataTrueStatic = listDataTrue;
                        var documents = GetEmrDocumentFile(
                            null,
                            listDataTrue.Select(o => o.ID).ToList(),
                            chkDowloadGroup.Checked,
                            chkAddPatientSign.Checked,
                            showWatermark
                        );

                        if (documents == null || !documents.Any())
                        {
                            MessageManager.Show(ResourceMessage.KhongLayDuocFile);
                            return;
                        }

                        string treatmentCode = listDataTrue.First().TREATMENT_CODE ?? "NO_CODE";
                        string patientName = listDataTrue.First().VIR_PATIENT_NAME ?? "UNKNOWN";
                        string safePatientName = string.Join("_", patientName.Split(Path.GetInvalidFileNameChars()));

                        string baseFolder = Path.GetDirectoryName(openFolder.FileName);
                        if (string.IsNullOrEmpty(baseFolder) || !Directory.Exists(baseFolder))
                        {
                            baseFolder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                        }

                        string directoryPath = Path.Combine(baseFolder, string.Format("{0}_{1}", treatmentCode, safePatientName));
                        if (!Directory.Exists(directoryPath))
                        {
                            Directory.CreateDirectory(directoryPath);
                        }
                        int count = 1;

                        Dictionary<long, string> lstURL = new Dictionary<long, string>();
                        foreach (var item in documents)
                        {
                            string safeFileName = string.Join("_", item.DocumentName.Split(Path.GetInvalidFileNameChars()));
                            string filePath = Path.Combine(directoryPath,
                                string.Format("{0}_{1}.{2}", count.ToString(), safeFileName, item.Extension));
                            Inventec.Common.Logging.LogSystem.Info(
    String.Format("[Download PDF] DocumentName={0}, ID={1}, IsSigned={2}, ShowWatermark={3}, Base64Length={4}",
                  item.DocumentName, item.DocumentId, isSigned, showWatermark, item.Base64Data?.Length));
                            if (isSigned)
                            {

                                Utils.ByteToFile(Utils.StreamToByte(new MemoryStream(Convert.FromBase64String(item.Base64Data))), filePath);
                            }
                            else
                            {
                                MemoryStream pdfStream = new MemoryStream(Convert.FromBase64String(item.Base64Data));
                                pdfStream.Position = 0;

                                InsertPageOne(pdfStream, null, filePath, null, 0);
                            }

                            count++;
                        }
                        MessageManager.ShowAlert(this, ResourceMessage.ThongBao, ResourceMessage.TaiVeThanhCong);

                    }
                }
                #region Hien thi message thong bao
                MessageManager.ShowAlert(this, ResourceMessage.ThongBao, ResourceMessage.TaiVeThanhCong);
                #endregion
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        internal static BaseFont GetBaseFont()
        {
            string TAHOMA_TFF = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "tahoma.ttf");

            //Create a base font object making sure to specify IDENTITY-H
            return BaseFont.CreateFont(TAHOMA_TFF, BaseFont.IDENTITY_H, BaseFont.NOT_EMBEDDED);

        }

        private static List<int> GetConfigImage()
        {
            List<int> rs = new List<int>();
            try
            {
                // Doc qua cache LocalStorage.EmrConfig, khong qua SignLibrary.GlobalStore.EmrConfigs (xem GetFingerPrintDisplayFill)
                string vlAppearanceOption = Config.ConfigKey.GetEmrConfigValue("EMR.EMR_SIGN.SIGNATURE_APPEARANCE_OPTION");
                if (!String.IsNullOrEmpty(vlAppearanceOption))
                {
                    try
                    {
                        //vd: p:0|f:11|w:320|h:140
                        var arrOT = vlAppearanceOption.Split(new string[] { "|" }, StringSplitOptions.RemoveEmptyEntries);
                        if (arrOT != null && arrOT.Count() > 0)
                        {
                            foreach (string vop in arrOT)
                            {
                                if (!String.IsNullOrEmpty(vop))
                                {
                                    var arrOTDetail = vop.Split(new string[] { ":" }, StringSplitOptions.RemoveEmptyEntries);
                                    if (arrOTDetail != null && arrOTDetail.Count() > 1)
                                    {
                                        if (!String.IsNullOrEmpty(arrOTDetail[1]))
                                        {
                                            string k = arrOTDetail[0].ToLower();
                                            switch (k)
                                            {
                                                case "w":
                                                    int w = Inventec.Common.Integrate.TypeConvertParse.ToInt32(arrOTDetail[1]);
                                                    rs.Add(w);
                                                    break;
                                                case "h":
                                                    int h = Inventec.Common.Integrate.TypeConvertParse.ToInt32(arrOTDetail[1]);
                                                    rs.Add(h);
                                                    break;
                                                default:
                                                    break;
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                    catch (Exception ex1)
                    {
                        Inventec.Common.Logging.LogSystem.Warn(ex1);
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
            return rs;
        }
        static DisplayConfig DisplayConfig { get; set; }
        private DisplayConfigDTO GetDisplayConfig()
        {
            DisplayConfigDTO displayConfig = new DisplayConfigDTO();
            try
            {
                var configs = EmrConfigCFG.EmrConfigs;
                if (configs != null && configs.Count > 0)
                {
                    var cfgSignDisplayOption = configs.Where(o => o.KEY == "EMR.EMR_SIGN.SIGN_DISPLAY_OPTION").FirstOrDefault();
                    if (cfgSignDisplayOption != null)
                    {
                        string vlOption = !String.IsNullOrEmpty(cfgSignDisplayOption.VALUE) ? cfgSignDisplayOption.VALUE : cfgSignDisplayOption.DEFAULT_VALUE;
                        if (!String.IsNullOrEmpty(vlOption))
                        {
                            if (vlOption == "1")
                            {
                                displayConfig.TypeDisplay = Inventec.Common.SignFile.Constans.DISPLAY_RECTANGLE_TEXT;
                            }
                            else if (vlOption == "2")
                            {
                                displayConfig.TypeDisplay = Inventec.Common.SignFile.Constans.DISPLAY_IMAGE_STAMP;
                            }
                            else if (vlOption == "3")
                            {
                                displayConfig.IsDisplaySignature = false;
                            }
                            else
                            {
                                displayConfig.TypeDisplay = Inventec.Common.SignFile.Constans.DISPLAY_IMAGE_STAMP_WITH_TEXT;
                            }
                        }
                    }

                    var cfgAppearanceOption = configs.Where(o => o.KEY == "EMR.EMR_SIGN.SIGNATURE_APPEARANCE_OPTION").FirstOrDefault();
                    if (cfgAppearanceOption != null)
                    {
                        try
                        {
                            string vlAppearanceOption = !String.IsNullOrEmpty(cfgAppearanceOption.VALUE) ? cfgAppearanceOption.VALUE : cfgAppearanceOption.DEFAULT_VALUE;
                            if (!String.IsNullOrEmpty(vlAppearanceOption))
                            {
                                var arrOT = vlAppearanceOption.Split(new string[] { "|" }, StringSplitOptions.RemoveEmptyEntries);
                                if (arrOT != null && arrOT.Count() > 0)
                                {
                                    foreach (string vop in arrOT)
                                    {
                                        if (!String.IsNullOrEmpty(vop))
                                        {
                                            var arrOTDetail = vop.Split(new string[] { ":" }, StringSplitOptions.RemoveEmptyEntries);
                                            if (arrOTDetail != null && arrOTDetail.Count() > 1)
                                            {
                                                if (!String.IsNullOrEmpty(arrOTDetail[1]))
                                                {
                                                    string k = arrOTDetail[0].ToLower();
                                                    switch (k)
                                                    {
                                                        case "p":
                                                            int p = Inventec.Common.Integrate.TypeConvertParse.ToInt32(arrOTDetail[1]);
                                                            if (p >= 0 && !displayConfig.TextPosition.HasValue)
                                                            {
                                                                displayConfig.TextPosition = p;
                                                            }
                                                            break;
                                                        case "f":
                                                            int f = Inventec.Common.Integrate.TypeConvertParse.ToInt32(arrOTDetail[1]);
                                                            if (f > 0 && !displayConfig.SizeFont.HasValue)
                                                            {
                                                                displayConfig.SizeFont = f;
                                                            }
                                                            break;
                                                        case "w":
                                                            int w = Inventec.Common.Integrate.TypeConvertParse.ToInt32(arrOTDetail[1]);
                                                            if (w > 0 && !displayConfig.WidthRectangle.HasValue)
                                                            {
                                                                displayConfig.WidthRectangle = w;
                                                            }
                                                            break;
                                                        case "h":
                                                            int h = Inventec.Common.Integrate.TypeConvertParse.ToInt32(arrOTDetail[1]);
                                                            if (h > 0 && !displayConfig.HeightRectangle.HasValue)
                                                            {
                                                                displayConfig.HeightRectangle = h;
                                                            }
                                                            break;
                                                        case "a":
                                                            int a = Inventec.Common.Integrate.TypeConvertParse.ToInt32(arrOTDetail[1]);
                                                            if (a > 0)
                                                            {
                                                                displayConfig.Alignment = a;
                                                            }
                                                            break;
                                                        case "fs":
                                                            string fs = (arrOTDetail[1]).ToUpper();
                                                            if (!string.IsNullOrEmpty(fs))
                                                            {
                                                                if (fs.Contains("B") && !displayConfig.IsBold.HasValue)
                                                                    displayConfig.IsBold = true;
                                                                if (fs.Contains("I") && !displayConfig.IsItalic.HasValue)
                                                                    displayConfig.IsItalic = true;
                                                                if (fs.Contains("U") && !displayConfig.IsUnderlined.HasValue)
                                                                    displayConfig.IsUnderlined = true;
                                                            }
                                                            break;
                                                        case "fn":
                                                            string fn = arrOTDetail[1];
                                                            if (!string.IsNullOrEmpty(fn) && string.IsNullOrEmpty(displayConfig.FontName))
                                                            {
                                                                displayConfig.FontName = fn;
                                                            }
                                                            break;
                                                        default:
                                                            break;
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        catch (Exception ex1)
                        {
                            Inventec.Common.Logging.LogSystem.Warn(ex1);
                        }
                    }

                    var cfgSignInfoDisplayOption = configs.Where(o => o.KEY == "EMR.EMR_SIGN.SIGN_INFO_DISPLAY_OPTION").FirstOrDefault();
                    if (cfgSignInfoDisplayOption != null)
                    {
                        string vlSignInfoDisplayOption = !String.IsNullOrEmpty(cfgSignInfoDisplayOption.VALUE) ? cfgSignInfoDisplayOption.VALUE : cfgSignInfoDisplayOption.DEFAULT_VALUE;
                        if (!String.IsNullOrEmpty(vlSignInfoDisplayOption))
                        {
                            if (vlSignInfoDisplayOption == "1")
                            {
                                displayConfig.FormatRectangleText = Inventec.Common.SignFile.Constans.SIGN_TEXT_FORMAT_3_1;
                            }
                            else if (vlSignInfoDisplayOption == "2")
                            {
                                displayConfig.FormatRectangleText = Inventec.Common.SignFile.Constans.SIGN_TEXT_FORMAT_3__NO_DATE;
                            }
                            else if (vlSignInfoDisplayOption == "3")
                            {
                                displayConfig.FormatRectangleText = Inventec.Common.SignFile.Constans.SIGN_TEXT_FORMAT_3__NO_TITLE;
                            }
                            else
                            {
                                displayConfig.FormatRectangleText = vlSignInfoDisplayOption;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
            return displayConfig;
        }
        private DisplayConfig MapConfig()
        {
            DisplayConfig displayConfig = new DisplayConfig();
            try
            {

                DisplayConfigDTO displayConfigParam = GetDisplayConfig();

                if (displayConfigParam != null)
                {
                    if (displayConfigParam.WidthRectangle.HasValue)
                    {
                        displayConfig.WidthRectangle = displayConfigParam.WidthRectangle.Value;
                    }
                    if (displayConfigParam.HeightRectangle.HasValue)
                    {
                        displayConfig.HeightRectangle = displayConfigParam.HeightRectangle.Value;
                    }
                    if (displayConfigParam.SizeFont.HasValue)
                    {
                        displayConfig.SizeFont = displayConfigParam.SizeFont.Value;
                    }
                    if (displayConfigParam.TextPosition.HasValue)
                    {
                        displayConfig.TextPosition = (Inventec.Common.SignFile.Constans.TEXT_POSITON)displayConfigParam.TextPosition.Value;
                    }
                    if (displayConfigParam.TypeDisplay.HasValue)
                    {
                        displayConfig.TypeDisplay = displayConfigParam.TypeDisplay.Value;
                    }
                    if (displayConfigParam.IsDisplaySignature.HasValue)
                    {
                        displayConfig.IsDisplaySignature = displayConfigParam.IsDisplaySignature.Value;
                    }
                    if (!String.IsNullOrEmpty(displayConfigParam.FormatRectangleText))
                    {
                        displayConfig.FormatRectangleText = displayConfigParam.FormatRectangleText;
                    }
                    if (displayConfigParam.Titles != null)
                    {
                        displayConfig.Titles = displayConfigParam.Titles;
                    }
                    if (displayConfig.TextFormat == null)
                        displayConfig.TextFormat = new FontConfig();
                    if (displayConfigParam.Alignment != null)
                    {
                        displayConfig.TextFormat.Alignment = (Inventec.Common.SignFile.ALIGNMENT_OPTION)displayConfigParam.Alignment;
                    }
                    if (displayConfigParam.IsBold != null)
                    {
                        displayConfig.TextFormat.IsBold = displayConfigParam.IsBold.Value;
                    }
                    if (displayConfigParam.IsItalic != null)
                    {
                        displayConfig.TextFormat.IsItalic = displayConfigParam.IsItalic.Value;
                    }
                    if (displayConfigParam.IsUnderlined != null)
                    {
                        displayConfig.TextFormat.IsUnderlined = displayConfigParam.IsUnderlined.Value;
                    }
                    if (!string.IsNullOrEmpty(displayConfigParam.FontName))
                    {
                        displayConfig.TextFormat.FontName = displayConfigParam.FontName;
                    }
                }

            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            return displayConfig;
        }

        private static DisplayConfig ProcessFontSizeFit(DisplayConfig displayConfig)
        {

            try
            {
                int newSizeFont = 0;
                if (displayConfig.WidthRectangle > 0)
                {
                    if (displayConfig.WidthRectangle <= 30 && displayConfig.SizeFont >= 2)
                    {
                        newSizeFont = 1;
                    }
                    if (displayConfig.WidthRectangle <= 40 && displayConfig.SizeFont >= 3)
                    {
                        newSizeFont = 2;
                    }
                    else if (displayConfig.WidthRectangle <= 60 && displayConfig.SizeFont >= 4)
                    {
                        newSizeFont = 3;
                    }
                    else if (displayConfig.WidthRectangle <= 80 && displayConfig.SizeFont >= 5)
                    {
                        newSizeFont = 4;
                    }
                    else if (displayConfig.WidthRectangle <= 120 && displayConfig.SizeFont >= 6)
                    {
                        newSizeFont = 5;
                    }
                    else if (displayConfig.WidthRectangle <= 160 && displayConfig.SizeFont >= 7)
                    {
                        newSizeFont = 6;
                    }
                }
                if (displayConfig.SizeFont != newSizeFont && newSizeFont > 0)
                {
                    displayConfig.SizeFont = newSizeFont;
                    Inventec.Common.Logging.LogSystem.Debug("Kiem tra SizeFont cua vung chu ky, neu do rong cua vung ky duoc cau hinh  khong phu hop voi SizeFont thi tu dong dieu chinh cho phu hop____" +
                        Inventec.Common.Logging.LogUtil.TraceData("oldSizeFont", displayConfig.SizeFont) +
                        Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => newSizeFont), newSizeFont));
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }

            DisplayConfig result = displayConfig;
            return result;
        }
        //private static void ProcessInsertPatientSign(PdfReader readerWorking, string outPathFile, long documentId, List<EMR_SIGN> signAlls)
        //{
        //    try
        //    {
        //        DisplayConfig = ProcessFontSizeFit(DisplayConfig);
        //        using (FileStream fs_ = File.Open(outPathFile, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite))
        //        {
        //            using (PdfStamper stam = new PdfStamper(readerWorking, fs_))
        //            {
        //                var signElectronics = (signAlls != null && signAlls.Count > 0) ? signAlls.Where(o => o.IS_SIGN_ELECTRONIC == 1 && o.COOR_X_RECTANGLE > 0 && o.COOR_Y_RECTANGLE > 0 && o.DOCUMENT_ID == documentId).ToList() : null;
        //                if (signElectronics != null && signElectronics.Count > 0)
        //                {
        //                    foreach (var itemsignElectronic in signElectronics)
        //                    {
        //                        int pageNum = (int)(itemsignElectronic.PAGE_NUMBER ?? 1);
        //                        // Đẩy ảnh ký và tên ký xuống dưới 1 đoạn so với toạ độ cấu hình
        //                        float signShiftDown = 20f;
        //                        PdfContentByte cbo = stam.GetOverContent(pageNum);
        //                        cbo.SetColorFill(iTextSharp.text.BaseColor.BLACK);
        //                        cbo.SetFontAndSize(GetBaseFont(), DisplayConfig.SizeFont);
        //                        if (itemsignElectronic.SIGN_IMAGE != null)
        //                        {
        //                            iTextSharp.text.Image image = iTextSharp.text.Image.GetInstance(itemsignElectronic.SIGN_IMAGE);

        //                            float widthImagePercent = 0;
        //                            if (DisplayConfig.TextPosition == Constans.TEXT_POSITON.x100)
        //                            {
        //                                widthImagePercent = 100;
        //                            }
        //                            else if (DisplayConfig.TextPosition == Constans.TEXT_POSITON.x25x75)
        //                            {
        //                                widthImagePercent = 25;
        //                            }
        //                            else if (DisplayConfig.TextPosition == Constans.TEXT_POSITON.x30x70)
        //                            {
        //                                widthImagePercent = 30;
        //                            }
        //                            else if (DisplayConfig.TextPosition == Constans.TEXT_POSITON.x40x60)
        //                            {
        //                                widthImagePercent = 40;
        //                            }
        //                            else if (DisplayConfig.TextPosition == Constans.TEXT_POSITON.x50x50)
        //                            {
        //                                widthImagePercent = 50;
        //                            }
        //                            else if (DisplayConfig.TextPosition == Constans.TEXT_POSITON.x60x40)
        //                            {
        //                                widthImagePercent = 40;
        //                            }
        //                            else if (DisplayConfig.TextPosition == Constans.TEXT_POSITON.x70x30)
        //                            {
        //                                widthImagePercent = 30;
        //                            }
        //                            else if (DisplayConfig.TextPosition == Constans.TEXT_POSITON.x75x25)
        //                            {
        //                                widthImagePercent = 25;
        //                            }

        //                            float imageSpacing = 10f;
        //                            float plusH = SignPdfAsynchronous.ProcessHeightPlus(widthImagePercent, DisplayConfig);

        //                            float maxWidth = DisplayConfig.WidthRectangle * widthImagePercent / 100f;
        //                            float maxHeight = DisplayConfig.HeightRectangle - plusH - imageSpacing;

        //                            image.ScaleToFit(maxWidth, maxHeight);

        //                            if (DisplayConfig.SignaltureImageWidth > 0 && image.ScaledWidth > DisplayConfig.SignaltureImageWidth)
        //                            {
        //                                float scaleRatio = DisplayConfig.SignaltureImageWidth / image.ScaledWidth;
        //                                image.ScaleAbsolute(image.ScaledWidth * scaleRatio, image.ScaledHeight * scaleRatio);
        //                            }

        //                            float centerX = (float)itemsignElectronic.COOR_X_RECTANGLE - (image.ScaledWidth / 2);
        //                            float posY = (float)itemsignElectronic.COOR_Y_RECTANGLE + imageSpacing - signShiftDown;
        //                            image.SetAbsolutePosition(centerX, posY);

        //                            var signStr = !string.IsNullOrEmpty(itemsignElectronic.RELATION_PEOPLE_NAME) ? string.Format("{0}({1})", itemsignElectronic.RELATION_PEOPLE_NAME, itemsignElectronic.RELATION_NAME) : itemsignElectronic.VIR_PATIENT_NAME;

        //                            float textY = (float)itemsignElectronic.COOR_Y_RECTANGLE - signShiftDown;
        //                            var document = listDataTrueStatic.FirstOrDefault(o => o.ID == documentId);
        //                            switch (document.PATIENT_SIGNATURE_DISPLAY_TYPE)
        //                            {
        //                                case 0:
        //                                    cbo.AddImage(image);
        //                                    break;
        //                                case 1:
        //                                    cbo.BeginText();
        //                                    cbo.ShowTextAligned(PdfContentByte.ALIGN_CENTER, String.Format("{0} đã ký", signStr, ""), (float)itemsignElectronic.COOR_X_RECTANGLE, textY, 0f);
        //                                    cbo.EndText();
        //                                    break;
        //                                case 2:
        //                                    cbo.AddImage(image);
        //                                    break;
        //                                default:
        //                                    cbo.AddImage(image);
        //                                    cbo.BeginText();
        //                                    cbo.ShowTextAligned(PdfContentByte.ALIGN_CENTER, String.Format("{0} đã ký", signStr, ""), (float)itemsignElectronic.COOR_X_RECTANGLE, textY, 0f);
        //                                    cbo.EndText();
        //                                    break;
        //                            }
        //                        }
        //                        else if (itemsignElectronic != null && itemsignElectronic.COOR_X_RECTANGLE.HasValue && itemsignElectronic.COOR_Y_RECTANGLE.HasValue)
        //                        {
        //                            var signStr = !string.IsNullOrEmpty(itemsignElectronic.RELATION_PEOPLE_NAME) ? string.Format("{0}({1})", itemsignElectronic.RELATION_PEOPLE_NAME, itemsignElectronic.RELATION_NAME) : itemsignElectronic.VIR_PATIENT_NAME;
        //                            cbo.ShowTextAligned(PdfContentByte.ALIGN_CENTER, String.Format("{0} đã ký", signStr, ""), (float)itemsignElectronic.COOR_X_RECTANGLE, (float)itemsignElectronic.COOR_Y_RECTANGLE - signShiftDown, 0f);
        //                        }

        //                        cbo.EndText();
        //                    }
        //                }
        //            }
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        LogSystem.Error(ex);
        //    }
        //}
        private static void ProcessInsertPatientSign(PdfReader readerWorking, string outPathFile, long documentId, List<EMR_SIGN> signAlls, string callerTag = "?")
        {
            try
            {
                LogPatientSignInput(documentId, signAlls, callerTag, readerWorking);
                DisplayConfig = ProcessFontSizeFit(DisplayConfig);

                var signElectronics = (signAlls != null && signAlls.Count > 0)
                    ? signAlls.Where(o => o.IS_SIGN_ELECTRONIC == 1
                                       && o.COOR_X_RECTANGLE > 0
                                       && o.COOR_Y_RECTANGLE > 0
                                       && o.DOCUMENT_ID == documentId).ToList()
                    : null;

                LogSystem.Info(string.Format(
                    "[FingerPrintSize][EmrDocument][{0}] Sau filter (IS_SIGN_ELECTRONIC=1, X>0, Y>0, DOCUMENT_ID={1}): con {2} dong ky de ve",
                    callerTag, documentId, (signElectronics == null ? 0 : signElectronics.Count)));

                // Khong co chu ky benh nhan cua van ban nay => giu nguyen byte file goc.
                // Mo PdfStamper du khong ve gi cung ghi lai file => mat hieu luc chu ky so da co.
                if (signElectronics == null || signElectronics.Count == 0)
                {
                    CopyOriginalPdf(readerWorking, outPathFile);
                    return;
                }

                // Append mode (incremental update): giu nguyen byte goc, chi noi them phan ve chu ky benh nhan
                // => chu ky so da co trong file van xac thuc duoc. File bi loi xref (rebuilt) thi iText khong cho append.
                bool isAppend = !readerWorking.IsRebuilt();
                if (!isAppend)
                {
                    LogSystem.Warn(string.Format(
                        "[EmrDocument][{0}] File PDF documentId={1} bi loi cau truc (rebuilt) => khong ghi append duoc, chu ky so (neu co) se mat hieu luc",
                        callerTag, documentId));
                }

                using (FileStream fs_ = File.Open(outPathFile, FileMode.Create, FileAccess.Write, FileShare.Read))
                using (PdfStamper stam = isAppend ? new PdfStamper(readerWorking, fs_, '\0', true) : new PdfStamper(readerWorking, fs_))
                {
                    foreach (var itemSign in signElectronics)
                    {
                        try
                        {
                            ProcessOneSign(stam, itemSign, documentId, callerTag);
                        }
                        catch (Exception signEx)
                        {
                            // 1 sign lỗi KHÔNG làm vỡ toàn bộ — log và bỏ qua
                            LogSystem.Warn(string.Format(
                                "Sign row failed (docId={0}, pageNum={1}): {2}",
                                documentId, itemSign.PAGE_NUMBER, signEx.Message));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogSystem.Error(ex);
                throw; // cho caller biết để fallback về bản gốc
            }
        }

        /// <summary>
        /// Ghi nguyen ven byte file PDF goc ma reader dang doc ra outPathFile (khong qua iText ghi lai).
        /// </summary>
        private static void CopyOriginalPdf(PdfReader readerWorking, string outPathFile)
        {
            RandomAccessFileOrArray source = readerWorking.SafeFile;
            source.ReOpen();
            source.Seek(0);
            byte[] bytes = new byte[(int)source.Length];
            source.ReadFully(bytes);
            File.WriteAllBytes(outPathFile, bytes);
        }

        /// <summary>
        /// Log toan bo dong ky nhan duoc va LY DO tung dong bi loai - dung khi anh van tay khong hien thi.
        /// Dat ten tham so log giong thu vien Inventec.Common.SignLibrary de do log 2 ben cung luc.
        /// </summary>
        private static void LogPatientSignInput(long documentId, List<EMR_SIGN> signAlls, string callerTag, PdfReader readerWorking)
        {
            try
            {
                LogSystem.Info(string.Format(
                    "[FingerPrintSize][EmrDocument][{0}] === VAO ProcessInsertPatientSign === documentId={1}, tong so dong ky nhan vao={2}, so trang PDF={3}, KhungKy: W={4}, H={5}, TextPosition={6}, SizeFont={7}, SignaltureImageWidth={8}",
                    callerTag, documentId, (signAlls == null ? 0 : signAlls.Count),
                    (readerWorking == null ? 0 : readerWorking.NumberOfPages),
                    (DisplayConfig == null ? 0 : DisplayConfig.WidthRectangle),
                    (DisplayConfig == null ? 0 : DisplayConfig.HeightRectangle),
                    (DisplayConfig == null ? (object)"null" : DisplayConfig.TextPosition),
                    (DisplayConfig == null ? 0 : DisplayConfig.SizeFont),
                    (DisplayConfig == null ? 0 : DisplayConfig.SignaltureImageWidth)));

                if (signAlls == null || signAlls.Count == 0) return;

                foreach (var sign in signAlls)
                {
                    string lyDoLoai = "";
                    if (sign.DOCUMENT_ID != documentId) lyDoLoai += "DOCUMENT_ID khac; ";
                    if (sign.IS_SIGN_ELECTRONIC != 1) lyDoLoai += "IS_SIGN_ELECTRONIC != 1; ";
                    if (!(sign.COOR_X_RECTANGLE > 0)) lyDoLoai += "COOR_X_RECTANGLE <= 0 (hoac null); ";
                    if (!(sign.COOR_Y_RECTANGLE > 0)) lyDoLoai += "COOR_Y_RECTANGLE <= 0 (hoac null) - toa do bake bang 0 se bi loai o day; ";
                    if (sign.SIGN_IMAGE == null || sign.SIGN_IMAGE.Length == 0) lyDoLoai += "SIGN_IMAGE rong => KHONG co anh de ve (server da bake anh vao PDF, plugin chi ve chu); ";

                    LogSystem.Info(string.Format(
                        "[FingerPrintSize][EmrDocument][{0}] Dong ky: ID={1}, DOCUMENT_ID={2}, PAGE_NUMBER={3}, IS_SIGN_ELECTRONIC={4}, IS_SIGN_BOARD={5}, X={6}, Y={7}, SIGN_IMAGE.Len={8}, PatientName='{9}', Relation='{10}' => {11}",
                        callerTag, sign.ID, sign.DOCUMENT_ID, sign.PAGE_NUMBER, sign.IS_SIGN_ELECTRONIC, sign.IS_SIGN_BOARD,
                        sign.COOR_X_RECTANGLE, sign.COOR_Y_RECTANGLE,
                        (sign.SIGN_IMAGE == null ? 0 : sign.SIGN_IMAGE.Length),
                        sign.VIR_PATIENT_NAME, sign.RELATION_PEOPLE_NAME,
                        (String.IsNullOrEmpty(lyDoLoai) ? "SE VE" : "BI LOAI/THIEU: " + lyDoLoai)));
                }
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
            }
        }

        private static void ProcessOneSign(PdfStamper stam, EMR_SIGN itemSign, long documentId, string callerTag = "?")
        {
            int pageNum = (int)(itemSign.PAGE_NUMBER ?? 1);
            if (pageNum < 1 || pageNum > stam.Reader.NumberOfPages)
            {
                LogSystem.Warn(string.Format(
                    "[FingerPrintSize][EmrDocument][{0}] BO QUA dong ky ID={1}: PAGE_NUMBER={2} ngoai pham vi 1..{3} => khong ve gi",
                    callerTag, itemSign.ID, pageNum, stam.Reader.NumberOfPages));
                return;
            }

            // Ha anh + dong chu xuong 20 so voi diem ky. Thu vien SignLibrary (man hinh xem) dung CUNG khoang nay
            // (WaterMarkProcess.PATIENT_SIGN_SHIFT_DOWN) de xem va In/Tai trung vi tri (viec 60846).
            const float signShiftDown = 20f;
            PdfContentByte cbo = stam.GetOverContent(pageNum);

            // SaveState/RestoreState: isolate trạng thái graphics cho row này
            cbo.SaveState();
            try
            {
                cbo.SetColorFill(iTextSharp.text.BaseColor.BLACK);
                cbo.SetFontAndSize(GetBaseFont(), DisplayConfig.SizeFont);

                var signStr = !string.IsNullOrEmpty(itemSign.RELATION_PEOPLE_NAME)
                    ? string.Format("{0}({1})", itemSign.RELATION_PEOPLE_NAME, itemSign.RELATION_NAME)
                    : itemSign.VIR_PATIENT_NAME;

                string signText = string.Format("{0} đã ký", signStr);

                if (itemSign.SIGN_IMAGE != null)
                {
                    var image = iTextSharp.text.Image.GetInstance(itemSign.SIGN_IMAGE);

                    // Dung chung quy tac nhan dien van tay cua thu vien SignLibrary (ti le khung anh + loai tru anh net muc bang ky),
                    // de chu ky bang ky gan vuong khong bi phong theo fill (viec 60846).
                    bool isFingerPrintImg = WaterMarkProcess.IsFingerPrintImage(itemSign.SIGN_IMAGE);
                    float widthImagePercent = GetWidthImagePercent(DisplayConfig.TextPosition);
                    float imageSpacing = 10f;
                    float plusH = SignPdfAsynchronous.ProcessHeightPlus(widthImagePercent, DisplayConfig);
                    // Dong bo WaterMarkProcess (xem/in): van tay dung CUNG co ban voi chu ky thuong, chi phong to khi
                    // cau hinh EMR.EMR_SIGN.FINGERPRINT_SIZE_OPTION co fill != 1. Truoc day lap kin ca khung => qua to.
                    float fingerPrintFill = GetFingerPrintDisplayFill();
                    bool isFingerPrintZoom = isFingerPrintImg && fingerPrintFill != 1.0f;
                    float maxWidth = DisplayConfig.WidthRectangle * widthImagePercent / 100f;
                    float maxHeight = DisplayConfig.HeightRectangle - plusH - imageSpacing;
                    if (isFingerPrintZoom)
                    {
                        maxWidth = maxWidth * fingerPrintFill;
                        maxHeight = maxHeight * fingerPrintFill;
                    }
                    // Anh bang ky/chu ky thuong: lay dung chieu rong server EMR ve o khung ky (giong thu vien khi xem), viec 60846.
                    if (!isFingerPrintImg)
                    {
                        float stampWidth = WaterMarkProcess.GetStampImageWidth(image, DisplayConfig, widthImagePercent, plusH);
                        if (stampWidth > 0 && stampWidth < maxWidth)
                        {
                            maxWidth = stampWidth;
                        }
                    }

                    float rawWidth = image.Width;
                    float rawHeight = image.Height;
                    image.ScaleToFit(maxWidth, maxHeight);
                    LogSystem.Info(string.Format(
                        "[FingerPrintSize][EmrDocument][{0}][KichThuocAnh] Anh {1} {2}x{3}, ratio(W/H)={4}, nguong<={5} => gioi han maxWidth={6}, maxHeight={7} (fill={8}, widthImagePercent={9}, plusH={10}, imageSpacing={11}) => ve ra {12}x{13}",
                        callerTag, (isFingerPrintImg ? "VAN TAY" : "CHU KY THUONG"), rawWidth, rawHeight,
                        (rawHeight > 0 ? rawWidth / rawHeight : 0f), FINGERPRINT_ASPECT_MAX,
                        maxWidth, maxHeight, fingerPrintFill, widthImagePercent, plusH, imageSpacing,
                        image.ScaledWidth, image.ScaledHeight));

                    if (!isFingerPrintZoom && DisplayConfig.SignaltureImageWidth > 0 && image.ScaledWidth > DisplayConfig.SignaltureImageWidth)
                    {
                        float scaleRatio = DisplayConfig.SignaltureImageWidth / image.ScaledWidth;
                        image.ScaleAbsolute(image.ScaledWidth * scaleRatio, image.ScaledHeight * scaleRatio);
                    }

                    float centerX = (float)itemSign.COOR_X_RECTANGLE - (image.ScaledWidth / 2);
                    float posY = (float)itemSign.COOR_Y_RECTANGLE + imageSpacing - signShiftDown;
                    image.SetAbsolutePosition(centerX, posY);

                    float textY = (float)itemSign.COOR_Y_RECTANGLE - signShiftDown;
                    iTextSharp.text.Rectangle pageSizeLog = stam.Reader.GetPageSizeWithRotation(pageNum);
                    bool anhNamNgoaiTrang = pageSizeLog != null
                        && (posY + image.ScaledHeight < pageSizeLog.Bottom || posY > pageSizeLog.Top
                            || centerX + image.ScaledWidth < pageSizeLog.Left || centerX > pageSizeLog.Right);
                    LogSystem.Info(string.Format(
                        "[FingerPrintSize][EmrDocument][{0}][ViTriAnh] Toa do diem ky (X={1}, Y={2}), signShiftDown={3} => ve anh goc duoi-trai (X={4}, Y={5}), anh chiem Y={5}..{6}, dong chu ky tai Y={7}, trang {8} kich thuoc {9}x{10}{11}",
                        callerTag, itemSign.COOR_X_RECTANGLE, itemSign.COOR_Y_RECTANGLE, signShiftDown,
                        centerX, posY, posY + image.ScaledHeight, textY, pageNum,
                        (pageSizeLog == null ? 0 : pageSizeLog.Width), (pageSizeLog == null ? 0 : pageSizeLog.Height),
                        (anhNamNgoaiTrang ? " *** ANH NAM NGOAI VUNG TRANG => KHONG HIEN THI ***" : "")));
                    // listDataTrueStatic co the null (luong goi chua gan) -> khong duoc nem loi, ve theo mac dinh ANH + CHU.
                    var document = listDataTrueStatic != null ? listDataTrueStatic.FirstOrDefault(o => o.ID == documentId) : null;
                    int displayType = document != null && document.PATIENT_SIGNATURE_DISPLAY_TYPE.HasValue
                        ? (int)document.PATIENT_SIGNATURE_DISPLAY_TYPE.Value
                        : -1;

                    LogSystem.Info(string.Format(
                        "[FingerPrintSize][EmrDocument][{0}][SignDisplayType] PATIENT_SIGNATURE_DISPLAY_TYPE={1} => {2}",
                        callerTag, displayType,
                        (displayType == 0 ? "0: CHI ANH"
                         : displayType == 1 ? "1: CHI CHU 'da ky' - KHONG VE ANH"
                         : displayType == 2 ? "2: ANH + CHU"
                         : "default: ANH + CHU")));

                    switch (displayType)
                    {
                        case 0:
                            cbo.AddImage(image);
                            break;

                        case 2:
                            // Đồng bộ với thư viện: type 2 = ẢNH + CHỮ "đã ký" (trước đây bị coi là chỉ ảnh giống case 0).
                            cbo.AddImage(image);
                            DrawSignText(cbo, signText, (float)itemSign.COOR_X_RECTANGLE, textY);
                            break;

                        case 1:
                            DrawSignText(cbo, signText, (float)itemSign.COOR_X_RECTANGLE, textY);
                            break;

                        default:
                            cbo.AddImage(image);
                            DrawSignText(cbo, signText, (float)itemSign.COOR_X_RECTANGLE, textY);
                            break;
                    }
                }
                else if (itemSign.COOR_X_RECTANGLE.HasValue && itemSign.COOR_Y_RECTANGLE.HasValue
                    && (itemSign.IS_SIGN_BOARD ?? 0) != 1 && itemSign.IS_SIGN_ELECTRONIC == pageNum)
                {
                    // Dieu kien giong thu vien khi xem: ky bang ky ma khong co anh (server da ve san vao file) thi KHONG ve them chu.
                    LogSystem.Warn(string.Format(
                        "[FingerPrintSize][EmrDocument][{0}] Dong ky ID={1} KHONG CO SIGN_IMAGE => chi ve dong chu tai (X={2}, Y={3}). Neu server da bake anh vao PDF thi anh phai co san trong file goc",
                        callerTag, itemSign.ID, itemSign.COOR_X_RECTANGLE, (float)itemSign.COOR_Y_RECTANGLE - signShiftDown));
                    DrawSignText(cbo, signText, (float)itemSign.COOR_X_RECTANGLE, (float)itemSign.COOR_Y_RECTANGLE - signShiftDown);
                }
            }
            finally
            {
                cbo.RestoreState();
            }
        }

        // Đồng bộ với thư viện SignLibrary (WaterMarkProcess): ngưỡng nhận diện ảnh vân tay + hệ số lấp đầy khung khi hiển thị.
        /// <summary>
        /// Ve dong chu "... da ky" can giua tai (x, y). PHAI boc BeginText/EndText: iTextSharp chi tu mo BT khi tai lieu
        /// tagged, con PdfStamper thuong thi ShowTextAligned ghi Tj ngoai BT/ET => chu khong hien khi in (giong WaterMarkProcess).
        /// </summary>
        private static void DrawSignText(PdfContentByte cbo, string text, float x, float y)
        {
            cbo.BeginText();
            try
            {
                cbo.ShowTextAligned(PdfContentByte.ALIGN_CENTER, text, x, y, 0f);
            }
            finally
            {
                cbo.EndText();
            }
        }

        private const float FINGERPRINT_ASPECT_MAX = 1.3f;
        private const float FINGERPRINT_SCALE_MIN = 0.5f;
        private const float FINGERPRINT_SCALE_MAX = 3.0f;
        private const string FINGERPRINT_SIZE_OPTION_KEY = "EMR.EMR_SIGN.FINGERPRINT_SIZE_OPTION";

        /// <summary>
        /// He so phong to anh van tay (tham so fill trong EMR.EMR_SIGN.FINGERPRINT_SIZE_OPTION, vd "rs:1|fill:1.5|ov:1").
        /// Cach parse giong SignLibrary.GlobalStore. Khong cau hinh => 1.
        /// Doc qua cache LocalStorage.EmrConfig (Config.ConfigKey.GetEmrConfigValue), KHONG qua SignLibrary.GlobalStore.EmrConfigs:
        /// goi getter do truoc khi thu vien ky nhan DTI lam consumer EMR cua thu vien bi tao voi dia chi null cho ca phien.
        /// </summary>
        private static float GetFingerPrintDisplayFill()
        {
            try
            {
                string vl = Config.ConfigKey.GetEmrConfigValue(FINGERPRINT_SIZE_OPTION_KEY);
                if (String.IsNullOrWhiteSpace(vl)) return 1.0f;
                foreach (string option in vl.Split(new string[] { "|" }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var detail = option.Split(new string[] { ":" }, StringSplitOptions.RemoveEmptyEntries);
                    if (detail.Length < 2 || detail[0].Trim().ToLower() != "fill") continue;
                    float value;
                    if (float.TryParse(detail[1].Trim().Replace(',', '.'), System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out value)
                        && value >= FINGERPRINT_SCALE_MIN && value <= FINGERPRINT_SCALE_MAX)
                        return value;
                }
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
            }
            return 1.0f;
        }


        // Tách logic mapping TextPosition → percent ra cho sạch (không đổi logic)
        private static float GetWidthImagePercent(Constans.TEXT_POSITON textPosition)
        {
            switch (textPosition)
            {
                case Constans.TEXT_POSITON.x100: return 100f;
                case Constans.TEXT_POSITON.x25x75: return 25f;
                case Constans.TEXT_POSITON.x30x70: return 30f;
                case Constans.TEXT_POSITON.x40x60: return 40f;
                case Constans.TEXT_POSITON.x50x50: return 50f;
                case Constans.TEXT_POSITON.x60x40: return 40f;
                case Constans.TEXT_POSITON.x70x30: return 30f;
                case Constans.TEXT_POSITON.x75x25: return 25f;
                default: return 50f;
            }
        }

        internal static void InsertPageOne(Stream sourceFile, string streamSourceStr, string desFileJoined, List<EMR_SIGN> signAlls, long documentId)
        {
            iTextSharp.text.pdf.PdfReader reader1 = null;
            if (signAlls != null && signAlls.Count > 0)
            {
                if (sourceFile != null)
                {
                    reader1 = new PdfReader(sourceFile);
                }
                if (!string.IsNullOrEmpty(streamSourceStr))
                {
                    reader1 = new PdfReader(streamSourceStr);
                }
                ProcessInsertPatientSign(reader1, desFileJoined, documentId, signAlls, "InsertPageOne");
            }
            else if (sourceFile != null)
            {
                using (Stream saveFile = File.Open(desFileJoined, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite))
                {
                    sourceFile.CopyTo(saveFile);
                }
            }
            else if (!string.IsNullOrEmpty(streamSourceStr))
            {
                reader1 = new PdfReader(streamSourceStr);
                ProcessInsertPatientSign(reader1, desFileJoined, documentId, signAlls, "InsertPageOne");
            }
            try
            {
                if (reader1 != null)
                    reader1.Close();
            }
            catch { }
        }

        private void treeListDocument_LeftCoordChanged(object sender, EventArgs e)
        {
            try
            {
                TreeList view = sender as TreeList;
                if (view.LeftCoord >= 33)
                {
                    pictureEdit1.Visible = false;
                }
                else
                {
                    pictureEdit1.Visible = true;
                }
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
                    if (!string.IsNullOrEmpty(txtTreatmentCode.Text))
                    {
                        string code = txtTreatmentCode.Text.Trim();
                        if (code.Length < 12)
                        {
                            code = string.Format("{0:000000000000}", Convert.ToInt64(code));
                            txtTreatmentCode.Text = code;
                        }
                    }
                    FillDatagctFormList();
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void chkMergeDoc_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                HIS.Desktop.Library.CacheClient.ControlStateRDO csAddOrUpdate = (this.currentControlStateRDO != null && this.currentControlStateRDO.Count > 0) ? this.currentControlStateRDO.Where(o => o.KEY == ControlStateConstant.CHECK_MERGE_DOC && o.MODULE_LINK == ControlStateConstant.MODULE_LINK).FirstOrDefault() : null;
                Inventec.Common.Logging.LogSystem.Debug(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => csAddOrUpdate), csAddOrUpdate));
                if (csAddOrUpdate != null)
                {
                    csAddOrUpdate.VALUE = (chkMergeDoc.Checked ? "1" : "");
                }
                else
                {
                    csAddOrUpdate = new HIS.Desktop.Library.CacheClient.ControlStateRDO();
                    csAddOrUpdate.KEY = ControlStateConstant.CHECK_MERGE_DOC;
                    csAddOrUpdate.VALUE = (chkMergeDoc.Checked ? "1" : "");
                    csAddOrUpdate.MODULE_LINK = ControlStateConstant.MODULE_LINK;
                    if (this.currentControlStateRDO == null)
                        this.currentControlStateRDO = new List<HIS.Desktop.Library.CacheClient.ControlStateRDO>();
                    this.currentControlStateRDO.Add(csAddOrUpdate);
                }
                this.controlStateWorker.SetData(this.currentControlStateRDO);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void gridViewSign_RowCellStyle(object sender, RowCellStyleEventArgs e)
        {
            try
            {
                DevExpress.XtraGrid.Views.Grid.GridView view = sender as DevExpress.XtraGrid.Views.Grid.GridView;
                if (e.RowHandle >= 0)
                {

                    V_EMR_SIGN pData = (V_EMR_SIGN)((IList)((BaseView)sender).DataSource)[e.RowHandle];
                    if (curentEmrDocument != null)
                    {
                        if (curentEmrDocument.SIGNERS != null)
                        {
                            if (e.Column.FieldName != "STT")
                            {
                                if (pData.PCA_SERIAL == null)
                                    e.Appearance.ForeColor = Color.Red;
                                else
                                    e.Appearance.ForeColor = Color.Blue;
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

        private void btnDelete_Click(object sender, EventArgs e)
        {
            try
            {
                SetStateButtonDelete();
                if (btnDelete.Enabled)
                {
                    string message = ResourceMessage.ThongBaoCoMuonXoaCacDuLieuDaChon;
                    if (MessageBox.Show(message, "", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    {
                        ProcessDelete();
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void ProcessDelete()
        {
            try
            {
                if (!Config.ConfigKey.IsHasConnectionEmr)
                    return;
                string configValue = Config.ConfigKey.DoNotAllowDeletingIfExistServiceReq;
                if (configValue == "1" && this.listDataTrue != null && this.listDataTrue.Count > 0)
                {
                    foreach (var doc in this.listDataTrue)
                    {
                        if (!string.IsNullOrEmpty(doc.SIGNERS) && !string.IsNullOrEmpty(doc.HIS_CODE))
                        {
                            // Tìm mã y lệnh trong HIS_CODE
                            string serviceReqCode = null;
                            var idx = doc.HIS_CODE.IndexOf("SERVICE_REQ_CODE:");
                            if (idx >= 0 && doc.HIS_CODE.Length > idx + 17)
                            {
                                serviceReqCode = doc.HIS_CODE.Substring(idx + 17, 12);
                                // Nếu lấy được mã y lệnh
                                if (!string.IsNullOrEmpty(serviceReqCode))
                                {
                                    // Gọi API kiểm tra y lệnh
                                    var filter = new MOS.Filter.HisServiceReqFilter();
                                    filter.SERVICE_REQ_CODE__EXACT = serviceReqCode;
                                    var serviceReqs = new BackendAdapter(new CommonParam()).Get<List<MOS.EFMODEL.DataModels.V_HIS_SERVICE_REQ>>(
                                        "api/HisServiceReq/GetView", ApiConsumers.MosConsumer, filter, null);
                                    // Nếu không tồn tại y lệnh hoặc loại văn bản là kết quả thì cho phép xóa
                                    bool isServiceResult = doc.DOCUMENT_TYPE_ID == IMSys.DbConfig.EMR_RS.EMR_DOCUMENT_TYPE.ID__SERVICE_RESULT;
                                    if (serviceReqs == null || serviceReqs.Count == 0 || isServiceResult)
                                    {
                                        continue;
                                    }
                                    // Nếu tồn tại y lệnh và chưa bị xóa thì không cho xóa
                                    var existReq = serviceReqs.FirstOrDefault(x => x.IS_DELETE != 1);
                                    if (existReq != null)
                                    {
                                        WaitingManager.Hide();
                                        MessageBox.Show(
                                            string.Format("Văn bản được gắn với y lệnh {0}. Vui lòng xóa y lệnh trước!", serviceReqCode),
                                            "Thông báo",
                                            MessageBoxButtons.OK,
                                            MessageBoxIcon.Warning);
                                        return;
                                    }
                                }
                            }
                        }
                    }
                }
                WaitingManager.Show();
                CommonParam param = new CommonParam();
                List<long> listEmrDocumentId = new List<long>();
                if (this.listDataTrue != null)
                {
                    listEmrDocumentId = this.listDataTrue.Select(o => o.ID).ToList();
                }

                bool apiResult = new BackendAdapter(param).Post<bool>("api/EmrDocument/DeleteList", ApiConsumers.EmrConsumer, listEmrDocumentId, param);
                if (apiResult)
                {
                    FillDatagctFormList();
                }

                WaitingManager.Hide();

                #region Hien thi message thong bao
                MessageManager.Show(this, param, apiResult);
                #endregion

                #region Neu phien lam viec bi mat, phan mem tu dong logout va tro ve trang login
                SessionManager.ProcessTokenLost(param);
                #endregion
            }
            catch (Exception ex)
            {
                WaitingManager.Hide();
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void Reload(bool obj)
        {
            try
            {
                checkreason = obj;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void chkDowloadGroup_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                HIS.Desktop.Library.CacheClient.ControlStateRDO csAddOrUpdate = (this.currentControlStateRDO != null && this.currentControlStateRDO.Count > 0) ? this.currentControlStateRDO.Where(o => o.KEY == chkDowloadGroup.Name && o.MODULE_LINK == ControlStateConstant.MODULE_LINK).FirstOrDefault() : null;
                Inventec.Common.Logging.LogSystem.Debug(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => csAddOrUpdate), csAddOrUpdate));
                if (csAddOrUpdate != null)
                {
                    csAddOrUpdate.VALUE = (chkDowloadGroup.Checked ? "1" : "");
                }
                else
                {
                    csAddOrUpdate = new HIS.Desktop.Library.CacheClient.ControlStateRDO();
                    csAddOrUpdate.KEY = chkDowloadGroup.Name;
                    csAddOrUpdate.VALUE = (chkDowloadGroup.Checked ? "1" : "");
                    csAddOrUpdate.MODULE_LINK = ControlStateConstant.MODULE_LINK;
                    if (this.currentControlStateRDO == null)
                        this.currentControlStateRDO = new List<HIS.Desktop.Library.CacheClient.ControlStateRDO>();
                    this.currentControlStateRDO.Add(csAddOrUpdate);
                }
                this.controlStateWorker.SetData(this.currentControlStateRDO);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void gridViewSign_CustomRowCellEdit(object sender, CustomRowCellEditEventArgs e)
        {
            try
            {
                GridView View = sender as GridView;
                if (e.RowHandle >= 0)
                {
                    if (e.Column.FieldName == "Icon_SignCancel")
                    {
                        var signTime = (gridViewSign.GetRowCellValue(e.RowHandle, "SIGN_TIME") ?? "").ToString();
                        var loginName = (gridViewSign.GetRowCellValue(e.RowHandle, "LOGINNAME") ?? "").ToString();
                        if (!string.IsNullOrEmpty(signTime) && (string.IsNullOrEmpty(loginName) || loginName.Equals(loginName)))
                            e.RepositoryItem = repCancelSign;
                        else
                            e.RepositoryItem = repNull;
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void repCancelSign_Click(object sender, EventArgs e)
        {
            try
            {
                var rowData = (V_EMR_SIGN)gridViewSign.GetFocusedRow();

                if (!string.IsNullOrEmpty(rowData.LOGINNAME))
                    GetReason(null);
                else
                {
                    frmSignCancel frm = new frmSignCancel(GetReason);
                    frm.ShowDialog();
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void GetReason(string reason)
        {
            try
            {
                var rowData = (V_EMR_SIGN)gridViewSign.GetFocusedRow();
                CommonParam param = new CommonParam();
                EMR.SDO.SignCancelSDO data = new EMR.SDO.SignCancelSDO();
                data.SignId = rowData.ID;
                data.CancelReason = reason;
                var resultData = new BackendAdapter(param).Post<bool>("api/EmrSign/Cancel", ApiConsumers.EmrConsumer, data, param);
                if (resultData)
                {
                    EmrDocumentADO rowEmrDocumentData = (EmrDocumentADO)treeListDocument.GetDataRecordByNode(treeListDocument.FocusedNode);
                    loadViewSign(rowEmrDocumentData.ID);
                }
                #region Hien thi message thong bao
                MessageManager.Show(this, param, resultData);
                #endregion
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void chkMerge_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                HIS.Desktop.Library.CacheClient.ControlStateRDO csAddOrUpdate = (this.currentControlStateRDO != null && this.currentControlStateRDO.Count > 0) ? this.currentControlStateRDO.Where(o => o.KEY == ControlStateConstant.CHECK_MERGE && o.MODULE_LINK == ControlStateConstant.MODULE_LINK).FirstOrDefault() : null;
                Inventec.Common.Logging.LogSystem.Debug(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => csAddOrUpdate), csAddOrUpdate));
                if (csAddOrUpdate != null)
                {
                    csAddOrUpdate.VALUE = (chkMerge.Checked ? "1" : "");
                }
                else
                {
                    csAddOrUpdate = new HIS.Desktop.Library.CacheClient.ControlStateRDO();
                    csAddOrUpdate.KEY = ControlStateConstant.CHECK_MERGE;
                    csAddOrUpdate.VALUE = (chkMerge.Checked ? "1" : "");
                    csAddOrUpdate.MODULE_LINK = ControlStateConstant.MODULE_LINK;
                    if (this.currentControlStateRDO == null)
                        this.currentControlStateRDO = new List<HIS.Desktop.Library.CacheClient.ControlStateRDO>();
                    this.currentControlStateRDO.Add(csAddOrUpdate);
                }
                this.controlStateWorker.SetData(this.currentControlStateRDO);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void chkNotFillZero_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                HIS.Desktop.Library.CacheClient.ControlStateRDO csAddOrUpdate = (this.currentControlStateRDO != null && this.currentControlStateRDO.Count > 0) ? this.currentControlStateRDO.Where(o => o.KEY == chkNotFillZero.Name && o.MODULE_LINK == ControlStateConstant.MODULE_LINK).FirstOrDefault() : null;
                if (csAddOrUpdate != null)
                {
                    csAddOrUpdate.VALUE = (chkNotFillZero.Checked ? "1" : "");
                }
                else
                {
                    csAddOrUpdate = new HIS.Desktop.Library.CacheClient.ControlStateRDO();
                    csAddOrUpdate.KEY = chkNotFillZero.Name;
                    csAddOrUpdate.VALUE = (chkNotFillZero.Checked ? "1" : "");
                    csAddOrUpdate.MODULE_LINK = ControlStateConstant.MODULE_LINK;
                    if (this.currentControlStateRDO == null)
                        this.currentControlStateRDO = new List<HIS.Desktop.Library.CacheClient.ControlStateRDO>();
                    this.currentControlStateRDO.Add(csAddOrUpdate);
                }
                this.controlStateWorker.SetData(this.currentControlStateRDO);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void chkAddPatientSign_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                HIS.Desktop.Library.CacheClient.ControlStateRDO csAddOrUpdate = (this.currentControlStateRDO != null && this.currentControlStateRDO.Count > 0) ? this.currentControlStateRDO.Where(o => o.KEY == chkAddPatientSign.Name && o.MODULE_LINK == ControlStateConstant.MODULE_LINK).FirstOrDefault() : null;
                if (csAddOrUpdate != null)
                {
                    csAddOrUpdate.VALUE = (chkAddPatientSign.Checked ? "1" : "");
                }
                else
                {
                    csAddOrUpdate = new HIS.Desktop.Library.CacheClient.ControlStateRDO();
                    csAddOrUpdate.KEY = chkAddPatientSign.Name;
                    csAddOrUpdate.VALUE = (chkAddPatientSign.Checked ? "1" : "");
                    csAddOrUpdate.MODULE_LINK = ControlStateConstant.MODULE_LINK;
                    if (this.currentControlStateRDO == null)
                        this.currentControlStateRDO = new List<HIS.Desktop.Library.CacheClient.ControlStateRDO>();
                    this.currentControlStateRDO.Add(csAddOrUpdate);
                }
                this.controlStateWorker.SetData(this.currentControlStateRDO);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void cboStatusPatientSign_ButtonClick(object sender, ButtonPressedEventArgs e)
        {

            try
            {
                if (e.Button.Kind == ButtonPredefines.Delete)
                {
                    cboStatusPatientSign.EditValue = null;
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void repEdit_Enable_ButtonClick(object sender, ButtonPressedEventArgs e)
        {
            try
            {
                Inventec.Desktop.Common.Modules.Module moduleData = HIS.Desktop.LocalStorage.LocalData.GlobalVariables.currentModuleRaws.Where(o => o.ModuleLink == "EMR.Desktop.Plugins.DocumentEdit").FirstOrDefault();
                if (moduleData == null) Inventec.Common.Logging.LogSystem.Error("khong tim thay moduleLink = EMR.Desktop.Plugins.DocumentEdit");
                if (moduleData.IsPlugin && moduleData.ExtensionInfo != null)
                {
                    var rowData = treeListDocument.GetDataRecordByNode(treeListDocument.FocusedNode) as EmrDocumentADO;
                    List<object> listArgs = new List<object>();
                    listArgs.Add((RefeshReference)FillDatagctFormList);
                    listArgs.Add(rowData.ID);
                    HIS.Desktop.ModuleExt.PluginInstanceBehavior.ShowModule(PluginInstance.GetModuleWithWorkingRoom(moduleData, 0, 0), listArgs);
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void PatientAndHomeRelatetiveSign(bool IsPatientSign, bool IsHomeRelativeSign)
        {
            try
            {
                var lstWarn = listDataTrue.Where(data => !string.IsNullOrEmpty(data.SIGNERS) && data.SIGNERS.Contains("#@!@#" + data.PATIENT_CODE)).ToList();
                if (lstWarn != null && lstWarn.Count > 0)
                {
                    DevExpress.XtraEditors.XtraMessageBox.Show(string.Format("Bệnh nhân/Người nhà đã ký văn bản {0}.", string.Join(", ", lstWarn.Select(o => string.Format("{0}({1})", o.DOCUMENT_NAME, o.DOCUMENT_CODE)))), Resources.ResourceMessage.ThongBao, System.Windows.Forms.MessageBoxButtons.OK);
                    return;
                }
                EMR.Filter.EmrRelationFilter filter = new EMR.Filter.EmrRelationFilter();
                var relationDatas = new BackendAdapter(new CommonParam()).Get<List<EMR_RELATION>>("api/EmrRelation/Get", ApiConsumer.ApiConsumers.EmrConsumer, filter, null);
                string RelationPeopleName = null;
                EMR_RELATION Relation = null;
                // vCong57201: ghi chú của bệnh nhân / người nhà (khóa EMR.EMR_SIGN.PATIENT_SIGN_DESCRIPTION_INFO.OPTION = 1) - hỏi MỘT lần cho cả lô
                bool isAskPatientSignNote = Config.ConfigKey.IsPatientSignDescriptionInfo;
                string patientSignNote = "";
                int index = 0;
                bool IsReloadSuccess = false;
                foreach (var item in listDataTrue)
                {
                    index++;
                    bool IsBreak = false;
                    if (IsHomeRelativeSign && string.IsNullOrEmpty(RelationPeopleName) && Relation == null)
                    {
                        frmHomeRelativeSign frm = new frmHomeRelativeSign(relationDatas, name => RelationPeopleName = name, relative => Relation = relative, closed => IsBreak = !closed);
                        frm.ShowDialog();
                    }
                    if (IsBreak)
                        break;
                    if (isAskPatientSignNote && index == 1)
                    {
                        // Hủy hộp thoại ghi chú => không ký văn bản nào
                        if (!Inventec.Common.SignLibrary.PatientSignNoteProcess.TryAskNote(IsHomeRelativeSign, "", out patientSignNote))
                            break;
                    }

                    int opt = 0; int.TryParse(Config.ConfigKey.PrintUsingWatermark, out opt);
                    bool showWatermark = (opt == 1 || opt == 2);
                    var file = GetEmrDocumentFile(item, null, null, null, showWatermark);
                    if (file == null || file.Count == 0)
                        continue;

                    SignLibraryGUIProcessor libraryProcessor = new SignLibraryGUIProcessor();

                    Inventec.Common.SignLibrary.ADO.InputADO inputADO = new EmrGenerateProcessor().GenerateInputADO(item.TREATMENT_CODE, item.DOCUMENT_CODE, item.DOCUMENT_NAME, currentModule.RoomId);
                    if (item.WIDTH != null && item.HEIGHT != null && item.RAW_KIND != null)
                    {
                        inputADO.PaperSizeDefault = new System.Drawing.Printing.PaperSize(item.PAPER_NAME, (int)item.WIDTH, (int)item.HEIGHT);
                        if (item.RAW_KIND != null)
                        {
                            inputADO.PaperSizeDefault.RawKind = (int)item.RAW_KIND;
                        }
                    }

                    inputADO.DTI = ConfigSystems.URI_API_ACS + "|" + ConfigSystems.URI_API_EMR + "|" + ConfigSystems.URI_API_FSS;
                    inputADO.DTI = String.Format("{0}|{1}|{2}|{3}|{4}|{5}", ConfigSystems.URI_API_ACS, ConfigSystems.URI_API_EMR, ConfigSystems.URI_API_FSS, Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetTokenData().TokenCode, Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetLoginName(), Inventec.UC.Login.Base.ClientTokenManagerStore.ClientTokenManager.GetUserName());
                    inputADO.IsSave = false;
                    inputADO.IsSign = true;//set true nếu cần gọi ký
                    inputADO.IsPatientSign = IsPatientSign;
                    inputADO.IsHomeRelativeSign = IsHomeRelativeSign;
                    inputADO.IsReject = false;
                    inputADO.IsPrint = false;
                    inputADO.IsExport = false;
                    inputADO.Relation = Relation;
                    inputADO.RelationPeopleName = RelationPeopleName;
                    inputADO.Treatment = new Inventec.Common.SignLibrary.DTO.TreatmentDTO();
                    inputADO.Treatment.TREATMENT_CODE = item.TREATMENT_CODE;//mã hồ sơ điều trị
                    inputADO.DocumentCode = item.DOCUMENT_CODE;
                    inputADO.DocumentName = item.DOCUMENT_NAME;
                    inputADO.IsRemoveSignPadBefore = index == listDataTrue.Count;
                    if (isAskPatientSignNote)
                    {
                        inputADO.SignReason = patientSignNote;// vCong57201: ghi chú chung cho mọi văn bản trong lô
                    }
                    var dto = libraryProcessor.SignNow(file[0].Base64Data, FileType.Pdf, inputADO);
                    if (dto != null && dto.Success)
                    {
                        IsReloadSuccess = true;
                        MessageManager.Show(this, new CommonParam(), dto != null && dto.Success);
                    }
                }
                if (IsReloadSuccess)
                    btnSearch_Click(null, null);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void btnPatientSign_Click(object sender, EventArgs e)
        {
            PatientAndHomeRelatetiveSign(true, false);
        }

        private void btnHomeRelativeSign_Click(object sender, EventArgs e)
        {
            PatientAndHomeRelatetiveSign(false, true);
        }

        private void layoutControl2_GroupExpandChanged(object sender, DevExpress.XtraLayout.Utils.LayoutGroupEventArgs e)
        {
            try
            {
                HIS.Desktop.Library.CacheClient.ControlStateRDO csAddOrUpdate = (this.currentControlStateRDO != null && this.currentControlStateRDO.Count > 0)
                    ? this.currentControlStateRDO.Where(o => o.KEY ==
                    layoutControlGroup4.Name
                    && o.MODULE_LINK == ControlStateConstant.MODULE_LINK).FirstOrDefault() : null;
                if (csAddOrUpdate != null)
                {
                    csAddOrUpdate.VALUE = (layoutControlGroup4.Expanded ? "1" : "");
                }
                else
                {
                    csAddOrUpdate = new HIS.Desktop.Library.CacheClient.ControlStateRDO();
                    csAddOrUpdate.KEY = layoutControlGroup4.Name;
                    csAddOrUpdate.VALUE = (layoutControlGroup4.Expanded ? "1" : "");
                    csAddOrUpdate.MODULE_LINK = ControlStateConstant.MODULE_LINK;
                    if (this.currentControlStateRDO == null)
                        this.currentControlStateRDO = new List<HIS.Desktop.Library.CacheClient.ControlStateRDO>();
                    this.currentControlStateRDO.Add(csAddOrUpdate);
                }
                this.controlStateWorker.SetData(this.currentControlStateRDO);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void btnDocumentScanned_Click(object sender, EventArgs e)
        {
            try
            {
                var treatmentCode = (txtTreatmentCode != null && !string.IsNullOrEmpty(txtTreatmentCode.Text)) ? txtTreatmentCode.Text : this.treatmentCode;
                var args = new List<object> { treatmentCode };
                HIS.Desktop.ModuleExt.PluginInstanceBehavior.ShowModule(
                    "EMR.Desktop.Plugins.ListEmrDocumentScaned",
                    this.currentModule.RoomId,
                    this.currentModule.RoomTypeId,
                    args);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }

        }

        private void btnDocument_Click(object sender, EventArgs e)
        {
            try
            {
                var treatmentCode = (txtTreatmentCode != null && !string.IsNullOrEmpty(txtTreatmentCode.Text)) ? txtTreatmentCode.Text : this.treatmentCode;
                var args = new List<object> { treatmentCode };
                HIS.Desktop.ModuleExt.PluginInstanceBehavior.ShowModule(
                    "EMR.Desktop.Plugins.ListEmrDocumentScaned",
                    this.currentModule.RoomId,
                    this.currentModule.RoomTypeId,
                    args);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }
    }
}
