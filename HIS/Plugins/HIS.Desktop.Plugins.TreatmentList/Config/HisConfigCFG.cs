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
using HIS.Desktop.LocalStorage.BackendData;
using HIS.Desktop.LocalStorage.HisConfig;
using HIS.Desktop.LocalStorage.LocalData;
using Inventec.Common.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HIS.Desktop.Plugins.TreatmentList.Config
{
    class HisConfigCFG
    {
        private const string CONFIG_KEY__PATIENT_TYPE_CODE__BHYT = "MOS.HIS_PATIENT_TYPE.PATIENT_TYPE_CODE.BHYT";//Doi tuong BHYT
        private const string CONFIG_KEY__PATIENT_TYPE_CODE__VP = "MOS.HIS_PATIENT_TYPE.PATIENT_TYPE_CODE.HOSPITAL_FEE";//Doi tuong VP

        private const string CONFIG_KEY__OLD_SYSTEM_INTEGRATION_TYPE = "MOS.OLD_SYSTEM.INTEGRATION_TYPE";
        private const string CONFIG_KEY__IS_TREATMENT_DAY_COUNT_6556 = "XML.EXPORT.4210.IS_TREATMENT_DAY_COUNT_6556";
        private const string CONFIG_KEY_MOS_HIS_HEIN_APPROVAL_SYNC_XML_FPT_OPTION = "MOS.HIS_HEIN_APPROVAL.SYNC_XML_FPT_OPTION";
        private const string HSSKAddressCFG = "HIS.Desktop.EhrViewer.LinkAddress";
        private const string HSSKBase64UrlParamInputCFG = "HIS.Desktop.EhrViewer.Base64UrlParamInput";
        private const string CONFIG_KEY__IS_ALLOW_PRINT_NO_MEDICINE = "HIS.Desktop.Plugins.ExamServiceReqExecute.IsAllowPrintNoMedicinePrescription";
        private const string CONFIG_KEY__MPS_PrintPrescription = "HIS.Desktop.Plugins.Library.PrintPrescription.Mps";
        private const string CONFIG_KEY__UnlockConditionOption = "HIS.Desktop.Plugins.TreatmentList.UnlockConditionOption";
        private const string CONFIG_KEY__IsRequiredReasonWhenOpenTreatment = "HIS.Desktop.Plugins.TreatmentList.IsRequiredReasonWhenOpenTreatment";
        private const string CONFIG_KEY__SearchPatientsAcrossHospital = "HIS.Desktop.Plugins.TreatmentList.SearchPatientsAcrossHospital";
        private const string CONFIG_KEY__AllowKskContractPrescription = "HIS.Desktop.Plugins.TreatmentList.ALLOW_KSK_CONTRACT_PRESCRIPTION";
        private const string CONFIG_KEY__AIConnectionInfo = "HIS.Desktop.AI.ConnectionInfo";
        private const string CONFIG_KEY__AIViewChatUrlFormat = "HIS.Desktop.AI.ViewChatUrlFormat";

        private const string CONFIG_KEY__ALLOW_FINISH_DIFFERENT_DEPARTMENT = "MOS.HIS_TREATMENT.ALLOW_FINISH_DIFFERENT_DEPARTMENT";
        private const string CONFIG_KEY_GuaranteeConnection = "MOS.HIS_TREATMENT.GUARANTEE_CONNECTION_INFO";
        private const string CONFIG_KEY__MUST_INPUT_SEVERE_ILLNESS_HOME_CODES = "MOS.HIS_TREATMENT_END_TYPE.MUST_INPUT_SEVERE_ILLNESS_HOME_CODES";
        private const string CONFIG_KEY__COMPENSATION_REFUND_ENABLE = "MOS.HIS_TREATMENT.COMPENSATION_REFUND_ENABLE";

        /// <summary>
        /// "1" = Check-in XML writes every health insurance card of the treatment joined by ";" (read by His.Bhyt.ExportXml).
        /// Not declared / other value = only the current card (as before).
        /// </summary>
        internal const string CONFIG_KEY__CHECKIN_MULTI_CARD_OPTION = "HIS.QD_130_BYT.CHECKIN.MULTI_CARD_OPTION";


        internal static string AIViewChatUrlFormat;
        internal static string AIConnectionInfo;
        internal static bool SearchPatientsAcrossHospital;

        /// <summary>
        /// HIS.Desktop.Plugins.TreatmentList.ALLOW_KSK_CONTRACT_PRESCRIPTION = 1 → hien nut
        /// "Ke don thuoc (kham suc khoe)" cho phep ke don thuoc cho ho so kham suc khoe theo hop dong.
        /// </summary>
        internal static bool AllowKskContractPrescription;
        internal static bool IsRequiredReasonWhenOpenTreatment;
        internal static bool IsUnlockConditionOption;
        internal static string HSSKAddress;
        internal static string HSSKBase64UrlParamInput;

        internal static string PatientTypeCode__BHYT;
        internal static long PatientTypeId__BHYT;
        internal static string PatientTypeCode__VP;
        internal static long PatientTypeId__VP;
        internal static string SYNC_XML_FPT_OPTION;
        internal static bool IsTreatmentDayCount6556;
        internal static bool IsAllowPrintNoMedicine;
        internal static string OldSystemIntegrationType;
        internal static string MPS_PrintPrescription;

        internal static bool isAllowFinishDifferentDepartment;
        public static string GuaranteeConnection;

        // MOS.HIS_TREATMENT.COMPENSATION_REFUND_ENABLE = 1 → enable compensation refund:
        // shows toggle button on row right-click + lets cashier bypass refund-amount cap when HIS_TREATMENT.IS_COMPENSATION = 1.
        internal static bool IsCompensationRefundEnable;

        /// <summary>
        /// Danh sách mã loại ra viện (TREATMENT_END_TYPE_CODE) phân cách bởi dấu ',' hoặc ';'.
        /// Khi loại ra viện của hồ sơ thuộc danh sách này → menu "Thông tin tử vong" đổi nhãn thành "Thông tin người bệnh nặng xin về".
        /// </summary>
        internal static HashSet<string> MustInputSevereIllnessHomeCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        static MOS.EFMODEL.DataModels.HIS_PATIENT_TYPE GetPatientTypeByCode(string code)
        {
            MOS.EFMODEL.DataModels.HIS_PATIENT_TYPE result = new MOS.EFMODEL.DataModels.HIS_PATIENT_TYPE();
            try
            {
                result = BackendDataWorker.Get<MOS.EFMODEL.DataModels.HIS_PATIENT_TYPE>().FirstOrDefault(o => o.PATIENT_TYPE_CODE == code);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }

            return result ?? new MOS.EFMODEL.DataModels.HIS_PATIENT_TYPE();
        }

        internal static void LoadConfig()
        {
            try
            {
                IsRequiredReasonWhenOpenTreatment = GetValue(CONFIG_KEY__IsRequiredReasonWhenOpenTreatment) == "1";
                IsUnlockConditionOption = GetValue(CONFIG_KEY__UnlockConditionOption) == "1";
                PatientTypeCode__BHYT = GetValue(CONFIG_KEY__PATIENT_TYPE_CODE__BHYT);
                PatientTypeId__BHYT = GetPatientTypeByCode(PatientTypeCode__BHYT).ID;
                PatientTypeCode__VP = GetValue(CONFIG_KEY__PATIENT_TYPE_CODE__VP);
                PatientTypeId__VP = GetPatientTypeByCode(PatientTypeCode__VP).ID;
                OldSystemIntegrationType = GetValue(CONFIG_KEY__OLD_SYSTEM_INTEGRATION_TYPE);
                IsTreatmentDayCount6556 = GetValue(CONFIG_KEY__IS_TREATMENT_DAY_COUNT_6556) == "1";
                HSSKAddress = GetValue(HSSKAddressCFG);
                HSSKBase64UrlParamInput = GetValue(HSSKBase64UrlParamInputCFG);
                SYNC_XML_FPT_OPTION = GetValue(CONFIG_KEY_MOS_HIS_HEIN_APPROVAL_SYNC_XML_FPT_OPTION);
                IsAllowPrintNoMedicine = GetValue(CONFIG_KEY__IS_ALLOW_PRINT_NO_MEDICINE) == GlobalVariables.CommonStringTrue;
                MPS_PrintPrescription = GetValue(CONFIG_KEY__MPS_PrintPrescription);
                SearchPatientsAcrossHospital = GetValue(CONFIG_KEY__SearchPatientsAcrossHospital) == "1";
                AllowKskContractPrescription = GetValue(CONFIG_KEY__AllowKskContractPrescription) == "1";
                AIConnectionInfo = GetValue(CONFIG_KEY__AIConnectionInfo);
                AIViewChatUrlFormat = GetValue(CONFIG_KEY__AIViewChatUrlFormat);
                isAllowFinishDifferentDepartment = GetValue(CONFIG_KEY__ALLOW_FINISH_DIFFERENT_DEPARTMENT) == "1";
                GuaranteeConnection = GetValue(CONFIG_KEY_GuaranteeConnection);
                IsCompensationRefundEnable = GetValue(CONFIG_KEY__COMPENSATION_REFUND_ENABLE) == "1";

                MustInputSevereIllnessHomeCodes.Clear();
                string rawCodes = GetValue(CONFIG_KEY__MUST_INPUT_SEVERE_ILLNESS_HOME_CODES);
                if (!string.IsNullOrWhiteSpace(rawCodes))
                {
                    foreach (var code in rawCodes.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        var trimmed = code.Trim();
                        if (!string.IsNullOrEmpty(trimmed))
                            MustInputSevereIllnessHomeCodes.Add(trimmed);
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private static string GetValue(string code)
        {
            string result = null;
            try
            {
                return HisConfigs.Get<string>(code);
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
                result = null;
            }
            return result;
        }
    }
}
