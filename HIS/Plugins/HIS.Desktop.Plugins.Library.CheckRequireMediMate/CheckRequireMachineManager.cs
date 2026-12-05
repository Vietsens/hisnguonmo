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
using HIS.Desktop.Plugins.Library.CheckRequireMediMate.ADO;
using HIS.Desktop.Plugins.Library.CheckRequireMediMate.Resources;
using Inventec.Common.Adapter;
using Inventec.Core;
using MOS.EFMODEL.DataModels;
using MOS.Filter;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace HIS.Desktop.Plugins.Library.CheckRequireMediMate
{
    /// <summary>
    /// TN-101 (V+ 63007, tai lieu 3688 / PT-63518): dich vu bat co HIS_SERVICE.IS_REQUIRE_MACHINE = 1 ("Bat buoc co may can lam sang")
    /// ma chua co thong tin may thuc hien thi KHONG cho ket thuc (hop thong bao chi co OK).
    /// - Ket thuc thuc hien dich vu: CheckRequireMediMateManager.CheckBeforeFinish* goi CheckBeforeFinish o day, nen moi man xu ly
    ///   da gan thu vien 3353 (Xu ly dich vu, Xu ly theo nhom, PTTT ban 1 va 2, Xu ly xet nghiem, Thuc hien xet nghiem) tu co kiem tra.
    /// - Ket thuc dieu tri: chi kiem khi khoa CHECK_WHEN_TREATMENT_FINISH_CFG = "1" (mac dinh khong kiem).
    /// "Co may" = HIS_SERE_SERV_EXT co MACHINE_ID/MACHINE_IDS hoac co dong HIS_SERE_SERV_TEIN co MACHINE_ID (may xet nghiem),
    /// cung nguon MA_MAY cua XML3. Man biet may dang chon ma chua luu (PTTT) thi truyen qua SereServCheckADO.HAS_MACHINE.
    /// Co dich vu doc "song" qua api/HisService/Get nhu thu vien 3353. Loi ky thuat -> ghi log va CHO QUA (fail-open).
    /// </summary>
    public static class CheckRequireMachineManager
    {
        /// <summary>Khoa HIS_CONFIG: "1" = kiem tra khi ket thuc dieu tri; gia tri khac hoac khong khai = khong kiem tra</summary>
        public const string CHECK_WHEN_TREATMENT_FINISH_CFG = "HIS.Desktop.Plugins.TreatmentFinish.CheckRequireMachineOption";

        /// <summary>Ket thuc thuc hien dich vu.</summary>
        /// <returns>true = duoc ket thuc; false = da hien hop chan</returns>
        public static bool CheckBeforeFinish(List<SereServCheckADO> sereServs)
        {
            try
            {
                List<SereServCheckADO> missing = GetMissingMachineServices(sereServs);
                return ShowBlockMessage(missing.Count > 0 ? BuildMessage(missing) : null);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
                return true;
            }
        }

        /// <summary>Ket thuc dieu tri, thu vien tu hien hop chan (man khong bao loi qua CommonParam).</summary>
        /// <returns>true = duoc ket thuc dieu tri; false = da hien hop chan</returns>
        public static bool CheckBeforeTreatmentFinish(long treatmentId)
        {
            try
            {
                return ShowBlockMessage(GetMessageBeforeTreatmentFinish(treatmentId));
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
                return true;
            }
        }

        /// <summary>Ket thuc dieu tri, man tu hien cau chan (vd them vao CommonParam.Messages).</summary>
        /// <returns>cau chan; null = duoc ket thuc dieu tri (tat khoa, khong thieu may hoac loi ky thuat)</returns>
        public static string GetMessageBeforeTreatmentFinish(long treatmentId)
        {
            try
            {
                if (treatmentId <= 0 || HIS.Desktop.LocalStorage.HisConfig.HisConfigs.Get<string>(CHECK_WHEN_TREATMENT_FINISH_CFG) != "1")
                {
                    return null;
                }

                List<SereServCheckADO> sereServs = CheckRequireMediMateManager.ConvertList(GetSereServByTreatmentId(treatmentId), SereServCheckADO.From);
                List<SereServCheckADO> missing = GetMissingMachineServices(sereServs);
                return missing.Count > 0 ? BuildMessage(missing) : null;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
                return null;
            }
        }

        /// <summary>
        /// Dich vu bat co "Bat buoc co may can lam sang" nhung chua co may. Luon tra list khac null; loi API -> list rong (fail-open).
        /// </summary>
        public static List<SereServCheckADO> GetMissingMachineServices(List<SereServCheckADO> sereServs)
        {
            List<SereServCheckADO> result = new List<SereServCheckADO>();
            try
            {
                List<SereServCheckADO> candidates = CheckRequireMediMateManager.GetCandidates(sereServs);
                if (candidates.Count == 0)
                {
                    return result;
                }

                HashSet<long> requireServiceIds = CheckRequireMediMateManager.GetRequireServiceIds(
                    candidates.Select(o => o.SERVICE_ID).Distinct().ToList(), o => o.IS_REQUIRE_MACHINE == 1);
                if (requireServiceIds == null || requireServiceIds.Count == 0)
                {
                    // Khong dich vu nao bat co (hoac loi API) -> ket thuc nhu cu
                    return result;
                }

                List<SereServCheckADO> requires = candidates.Where(o => requireServiceIds.Contains(o.SERVICE_ID) && o.HAS_MACHINE != true).ToList();
                if (requires.Count == 0)
                {
                    return result;
                }

                // Man khong biet may (HAS_MACHINE = null) -> doc may da luu tren server
                HashSet<long> havingMachine = GetSereServIdsHavingMachine(requires.Where(o => !o.HAS_MACHINE.HasValue).Select(o => o.ID).ToList());
                if (havingMachine == null)
                {
                    return result;
                }

                result = requires.Where(o => o.HAS_MACHINE == false || !havingMachine.Contains(o.ID)).ToList();

                Inventec.Common.Logging.LogSystem.Info("CheckRequireMachineManager: "
                    + Inventec.Common.Logging.LogUtil.TraceData("requireServiceIds", requireServiceIds)
                    + Inventec.Common.Logging.LogUtil.TraceData("missing", result.Select(o => new { o.ID, o.SERVICE_REQ_ID, o.TDL_SERVICE_CODE, o.HAS_MACHINE }).ToList()));
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
                result = new List<SereServCheckADO>();
            }
            return result;
        }

        private static string BuildMessage(List<SereServCheckADO> missing)
        {
            return String.Format(ResourceMessage.DichVuChuaCoThongTinMayCanLamSang, CheckRequireMediMateManager.BuildServiceLines(missing));
        }

        /// <returns>true khi khong co gi de chan; false sau khi hien hop chan</returns>
        private static bool ShowBlockMessage(string message)
        {
            if (String.IsNullOrEmpty(message))
            {
                return true;
            }
            Inventec.Common.Logging.LogSystem.Info("CheckRequireMachineManager: CHAN ket thuc. " + message);
            DevExpress.XtraEditors.XtraMessageBox.Show(message, ResourceMessage.ThongBao, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        /// <summary>
        /// SERE_SERV_ID da co may: HIS_SERE_SERV_EXT (MACHINE_ID hoac MACHINE_IDS), con lai xet HIS_SERE_SERV_TEIN (may xet nghiem).
        /// null khi loi API.
        /// </summary>
        private static HashSet<long> GetSereServIdsHavingMachine(List<long> sereServIds)
        {
            try
            {
                HashSet<long> result = new HashSet<long>();
                if (sereServIds == null || sereServIds.Count == 0)
                {
                    return result;
                }

                CommonParam param = new CommonParam();
                HisSereServExtFilter extFilter = new HisSereServExtFilter();
                extFilter.SERE_SERV_IDs = sereServIds;
                List<HIS_SERE_SERV_EXT> exts = new BackendAdapter(param).Get<List<HIS_SERE_SERV_EXT>>(
                    HisRequestUriStore.MOSHIS_SERE_SERV_EXT_GET, HIS.Desktop.ApiConsumer.ApiConsumers.MosConsumer, extFilter, param);
                if (exts == null && param.HasException)
                {
                    Inventec.Common.Logging.LogSystem.Warn("CheckRequireMachineManager: api/HisSereServExt/Get loi" + Inventec.Common.Logging.LogUtil.TraceData("param", param));
                    return null;
                }
                if (exts != null)
                {
                    result.UnionWith(exts
                        .Where(o => o != null && o.SERE_SERV_ID > 0 && (o.MACHINE_ID > 0 || !String.IsNullOrWhiteSpace(o.MACHINE_IDS)))
                        .Select(o => (long)o.SERE_SERV_ID));
                }

                List<long> remainIds = sereServIds.Where(o => !result.Contains(o)).ToList();
                if (remainIds.Count == 0)
                {
                    return result;
                }

                HisSereServTeinFilter teinFilter = new HisSereServTeinFilter();
                teinFilter.SERE_SERV_IDs = remainIds;
                List<HIS_SERE_SERV_TEIN> teins = new BackendAdapter(param).Get<List<HIS_SERE_SERV_TEIN>>(
                    HisRequestUriStore.MOSHIS_SERE_SERV_TEIN_GET, HIS.Desktop.ApiConsumer.ApiConsumers.MosConsumer, teinFilter, param);
                if (teins == null && param.HasException)
                {
                    Inventec.Common.Logging.LogSystem.Warn("CheckRequireMachineManager: api/HisSereServTein/Get loi" + Inventec.Common.Logging.LogUtil.TraceData("param", param));
                    return null;
                }
                if (teins != null)
                {
                    result.UnionWith(teins
                        .Where(o => o != null && o.SERE_SERV_ID > 0 && o.MACHINE_ID > 0)
                        .Select(o => (long)o.SERE_SERV_ID));
                }
                return result;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
                return null;
            }
        }

        /// <summary>Moi dich vu cua ho so (ket thuc dieu tri). API tu loai IS_DELETE = 1. null khi loi.</summary>
        private static List<HIS_SERE_SERV> GetSereServByTreatmentId(long treatmentId)
        {
            try
            {
                CommonParam param = new CommonParam();
                HisSereServFilter filter = new HisSereServFilter();
                filter.TREATMENT_ID = treatmentId;
                List<HIS_SERE_SERV> result = new BackendAdapter(param).Get<List<HIS_SERE_SERV>>(
                    HisRequestUriStore.MOSHIS_SERE_SERV_GET, HIS.Desktop.ApiConsumer.ApiConsumers.MosConsumer, filter, param);
                if (result == null && param.HasException)
                {
                    Inventec.Common.Logging.LogSystem.Warn("CheckRequireMachineManager: api/HisSereServ/Get theo TREATMENT_ID loi"
                        + Inventec.Common.Logging.LogUtil.TraceData("treatmentId", treatmentId)
                        + Inventec.Common.Logging.LogUtil.TraceData("param", param));
                }
                return result;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
                return null;
            }
        }
    }
}
