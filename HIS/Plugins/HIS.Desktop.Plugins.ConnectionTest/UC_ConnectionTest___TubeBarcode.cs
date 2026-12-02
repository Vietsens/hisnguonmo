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
using DevExpress.XtraTreeList.Columns;
using HIS.Desktop.ApiConsumer;
using HIS.Desktop.LocalStorage.BackendData;
using HIS.Desktop.LocalStorage.LocalData;
using HIS.Desktop.Plugins.ConnectionTest.ADO;
using HIS.Desktop.Plugins.ConnectionTest.Config;
using HIS.Desktop.Utility;
using Inventec.Common.Adapter;
using Inventec.Common.Logging;
using Inventec.Core;
using Inventec.Desktop.Common.Message;
using LIS.EFMODEL.DataModels;
using MOS.EFMODEL.DataModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace HIS.Desktop.Plugins.ConnectionTest
{
    /// <summary>
    /// Mã ống theo loại mẫu (PTTK BV ĐK Điện Biên, Phần B mục 4.1.2). Chỉ chạy khi
    /// LIS.LIS_SAMPLE.TAKE_SAMPLE.IS_TUBE_BARCODE_BY_SAMPLE_TYPE = 1; tắt thì mọi hàm thoát ngay, không gọi API mới.
    /// - Cây bên phải: xếp dịch vụ theo loại mẫu, thêm cột "Loại mẫu" ở dòng dịch vụ.
    /// - In barcode trên mẫu đã có mã ống: mở form Thông tin lấy mẫu để in theo ống, không in tem chung.
    /// - Menu chuột phải "In lại tem theo ống".
    /// - Tra KQ máy theo barcode: thêm mã ống của mẫu.
    /// </summary>
    public partial class UC_ConnectionTest : HIS.Desktop.Utility.UserControlBase
    {
        #region TubeBarcode - Declare

        private const string URI_GET_TUBES = "api/LisSample/GetTubes";
        private const string MODULE_LINK_SAMPLE_INFO = "LIS.Desktop.Plugins.SampleInfo";
        /// <summary>api/LisSample/GetTubes nhận tối đa 100 mẫu mỗi lần</summary>
        private const int TUBE_GET_MAX_SAMPLE = 100;

        private TreeListColumn colTubeSampleType;

        #endregion

        #region TubeBarcode - Tree

        /// <summary>Thêm cột "Loại mẫu" vào cây bên phải (sau khi khôi phục layout). Cấu hình tắt: không thêm.</summary>
        private void InitTubeSampleTypeColumn()
        {
            try
            {
                if (!LisConfigCFG.IsTubeBarcodeBySampleType || this.colTubeSampleType != null)
                    return;
                this.colTubeSampleType = new TreeListColumn();
                this.colTubeSampleType.Name = "colTubeSampleType";
                this.colTubeSampleType.FieldName = "TUBE_SAMPLE_TYPE_NAME";
                this.colTubeSampleType.Caption = "Loại mẫu";
                this.colTubeSampleType.ToolTip = "Loại mẫu của dịch vụ theo Danh mục dịch vụ kỹ thuật";
                this.colTubeSampleType.OptionsColumn.AllowEdit = false;
                this.colTubeSampleType.OptionsColumn.AllowFocus = false;
                this.colTubeSampleType.OptionsColumn.ReadOnly = true;
                this.colTubeSampleType.OptionsColumn.AllowSort = false;
                this.colTubeSampleType.Width = 70;
                this.treeListSereServTein.Columns.Add(this.colTubeSampleType);
                this.colTubeSampleType.VisibleIndex = this.grdColIndexName.VisibleIndex >= 0 ? this.grdColIndexName.VisibleIndex + 1 : 3;
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
            }
        }

        /// <summary>
        /// Cấu hình bật: xếp dịch vụ cha theo loại mẫu rồi SERVICE_NUM_ORDER, giữ thứ tự chỉ số con. Cấu hình tắt: trả nguyên danh sách.
        /// </summary>
        private List<TestLisResultADO> ApplyTubeSampleTypeOrder(List<TestLisResultADO> list)
        {
            try
            {
                if (!LisConfigCFG.IsTubeBarcodeBySampleType || list == null || list.Count == 0)
                    return list;
                List<string> serviceCodes = list.Where(o => o != null && !String.IsNullOrEmpty(o.SERVICE_CODE)).Select(o => o.SERVICE_CODE).Distinct().ToList();
                HashSet<string> codeSet = new HashSet<string>(serviceCodes);
                Dictionary<string, string> hisSampleTypeCodes = new Dictionary<string, string>();
                List<V_HIS_SERVICE> hisServices = BackendDataWorker.Get<V_HIS_SERVICE>();
                if (hisServices != null)
                {
                    foreach (var item in hisServices)
                    {
                        if (item == null || String.IsNullOrEmpty(item.SERVICE_CODE) || !codeSet.Contains(item.SERVICE_CODE)) continue;
                        if (!hisSampleTypeCodes.ContainsKey(item.SERVICE_CODE))
                            hisSampleTypeCodes.Add(item.SERVICE_CODE, item.SAMPLE_TYPE_CODE);
                    }
                }
                Dictionary<string, LIS_SAMPLE_TYPE> typeByServiceCode = TubeSampleTypeOrderProcessor.BuildSampleTypeByServiceCode(serviceCodes, hisSampleTypeCodes, this.SampleTypeAllList);
                return TubeSampleTypeOrderProcessor.Order(list, typeByServiceCode);
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
                return list;
            }
        }

        #endregion

        #region TubeBarcode - Tubes

        /// <summary>Mã ống đã cấp của mẫu. Cấu hình tắt: null, không gọi API. Lỗi hoặc backend chưa có API: null.</summary>
        private List<TubeResultADO> GetSampleTubes(long sampleId)
        {
            if (!LisConfigCFG.IsTubeBarcodeBySampleType || sampleId <= 0)
                return null;
            try
            {
                CommonParam param = new CommonParam();
                TubeGetInputADO input = new TubeGetInputADO();
                input.SampleIds = new List<long> { sampleId };
                List<TubeResultADO> rs = new BackendAdapter(param).Post<List<TubeResultADO>>(URI_GET_TUBES, ApiConsumers.LisConsumer, input, param);
                if (rs == null)
                {
                    LogSystem.Warn("ConnectionTest.GetTubes tra ve null. SampleId=" + sampleId);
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

        private bool SampleHasTubes(long sampleId)
        {
            List<TubeResultADO> tubes = this.GetSampleTubes(sampleId);
            return tubes != null && tubes.Any(o => !String.IsNullOrWhiteSpace(o.Barcode));
        }

        /// <summary>
        /// Gọi đầu onClickBtnPrintBarCode: mẫu đang chọn đã có mã ống thì mở form Thông tin lấy mẫu để chọn ống cần in,
        /// không in tem chung. Trả về false để chạy tiếp luồng cũ.
        /// </summary>
        private bool TryPrintBarcodeByTubes()
        {
            try
            {
                if (!LisConfigCFG.IsTubeBarcodeBySampleType)
                    return false;
                LisSampleADO row = (LisSampleADO)gridViewSample.GetFocusedRow();
                if (row == null || !this.SampleHasTubes(row.ID))
                    return false;
                this.OpenSampleInfoForTubes(row);
                return true;
            }
            catch (Exception ex)
            {
                WaitingManager.Hide();
                LogSystem.Error(ex);
                return false;
            }
        }

        /// <summary>
        /// Sau khi form Thông tin lấy mẫu (mở từ In barcode) đóng: mẫu đã có mã ống thì không in tiếp tem chung bằng dòng mẫu cũ.
        /// </summary>
        private bool IsSampleHasTubesAfterSampleInfo(LisSampleADO row)
        {
            try
            {
                if (!LisConfigCFG.IsTubeBarcodeBySampleType || row == null)
                    return false;
                return this.SampleHasTubes(row.ID);
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
                return false;
            }
        }

        /// <summary>Menu chuột phải "In lại tem theo ống": chỉ hiện khi cấu hình bật và mẫu đã có mã ống</summary>
        private bool IsTubeReprintAvailable(LisSampleADO row)
        {
            try
            {
                if (!LisConfigCFG.IsTubeBarcodeBySampleType || row == null)
                    return false;
                return this.SampleHasTubes(row.ID);
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
                return false;
            }
        }

        /// <summary>In lại tem theo ống: mở form Thông tin lấy mẫu của mẫu (kể cả mẫu đã chấp nhận) để tích ống và in</summary>
        private void ReprintTubes(LisSampleADO row)
        {
            try
            {
                if (row == null) return;
                this.OpenSampleInfoForTubes(row);
            }
            catch (Exception ex)
            {
                WaitingManager.Hide();
                LogSystem.Error(ex);
            }
        }

        private void OpenSampleInfoForTubes(LisSampleADO row)
        {
            WaitingManager.Hide();
            Inventec.Desktop.Common.Modules.Module moduleData = GlobalVariables.currentModuleRaws.Where(o => o.ModuleLink == MODULE_LINK_SAMPLE_INFO).FirstOrDefault();
            if (moduleData == null) throw new NullReferenceException("Not found module by ModuleLink = '" + MODULE_LINK_SAMPLE_INFO + "'");
            if (!moduleData.IsPlugin || moduleData.ExtensionInfo == null) throw new NullReferenceException("Module '" + MODULE_LINK_SAMPLE_INFO + "' is not plugin");

            List<object> listArgs = new List<object>();
            listArgs.Add(row);
            listArgs.Add(PluginInstance.GetModuleWithWorkingRoom(moduleData, this.currentModule.RoomId, this.currentModule.RoomTypeId));
            var extenceInstance = PluginInstance.GetPluginInstance(PluginInstance.GetModuleWithWorkingRoom(moduleData, this.currentModule.RoomId, this.currentModule.RoomTypeId), listArgs);
            if (extenceInstance == null) throw new ArgumentNullException("extenceInstance is null");
            ((Form)extenceInstance).ShowDialog();

            WaitingManager.Show();
            FillDataToGridControl();
            gridViewSample.RefreshData();
            WaitingManager.Hide();
        }

        /// <summary>
        /// In gộp barcode (Mps000496): mẫu đã có mã ống thì thay bằng 1 tem cho mỗi ống, mang mã ống, mã và tên loại mẫu,
        /// loại ống của ống (PTTK Phần A mục 9). Cấu hình tắt hoặc lỗi: trả nguyên danh sách.
        /// </summary>
        private List<V_LIS_SAMPLE> ExpandTubesForAggregatePrint(List<V_LIS_SAMPLE> samples)
        {
            try
            {
                if (!LisConfigCFG.IsTubeBarcodeBySampleType || samples == null || samples.Count == 0)
                    return samples;
                Dictionary<long, List<TubeResultADO>> tubesBySample = this.GetTubesBySampleIds(samples.Select(o => o.ID).Distinct().ToList());
                if (tubesBySample == null || tubesBySample.Count == 0)
                    return samples;

                List<V_LIS_SAMPLE> result = new List<V_LIS_SAMPLE>();
                foreach (var sample in samples)
                {
                    List<TubeResultADO> tubes;
                    if (!tubesBySample.TryGetValue(sample.ID, out tubes) || tubes == null || !tubes.Any(o => !String.IsNullOrWhiteSpace(o.Barcode)))
                    {
                        result.Add(sample);
                        continue;
                    }
                    foreach (var tube in tubes.Where(o => !String.IsNullOrWhiteSpace(o.Barcode)).OrderByDescending(o => o.IsMain))
                    {
                        V_LIS_SAMPLE label = new V_LIS_SAMPLE();
                        Inventec.Common.Mapper.DataObjectMapper.Map<V_LIS_SAMPLE>(label, sample);
                        LIS_SAMPLE_TYPE type = this.FindTubeSampleType(tube.SampleTypeId);
                        label.BARCODE = tube.Barcode;
                        label.SAMPLE_TYPE_ID = tube.SampleTypeId;
                        label.SAMPLE_TYPE_CODE = type != null ? type.SAMPLE_TYPE_CODE : null;
                        label.SAMPLE_TYPE_NAME = type != null ? type.SAMPLE_TYPE_NAME : null;
                        label.TUBE_TYPE_NAME = type != null ? type.TUBE_TYPE_NAME : null;
                        result.Add(label);
                    }
                }
                return result;
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
                return samples;
            }
        }

        /// <summary>Mã ống của nhiều mẫu, gọi api/LisSample/GetTubes tối đa 100 mẫu mỗi lần. Lỗi: null.</summary>
        private Dictionary<long, List<TubeResultADO>> GetTubesBySampleIds(List<long> sampleIds)
        {
            if (!LisConfigCFG.IsTubeBarcodeBySampleType || sampleIds == null || sampleIds.Count == 0)
                return null;
            Dictionary<long, List<TubeResultADO>> result = new Dictionary<long, List<TubeResultADO>>();
            try
            {
                for (int skip = 0; skip < sampleIds.Count; skip += TUBE_GET_MAX_SAMPLE)
                {
                    CommonParam param = new CommonParam();
                    TubeGetInputADO input = new TubeGetInputADO();
                    input.SampleIds = sampleIds.Skip(skip).Take(TUBE_GET_MAX_SAMPLE).ToList();
                    List<TubeResultADO> rs = new BackendAdapter(param).Post<List<TubeResultADO>>(URI_GET_TUBES, ApiConsumers.LisConsumer, input, param);
                    if (rs == null)
                    {
                        LogSystem.Warn("ConnectionTest.GetTubes (in gop) tra ve null");
                        return null;
                    }
                    foreach (var tube in rs.Where(o => o != null))
                    {
                        List<TubeResultADO> list;
                        if (!result.TryGetValue(tube.SampleId, out list))
                        {
                            list = new List<TubeResultADO>();
                            result.Add(tube.SampleId, list);
                        }
                        list.Add(tube);
                    }
                }
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
                return null;
            }
            return result;
        }

        private LIS_SAMPLE_TYPE FindTubeSampleType(long sampleTypeId)
        {
            LIS_SAMPLE_TYPE type = this.SampleTypeAllList != null ? this.SampleTypeAllList.FirstOrDefault(o => o != null && o.ID == sampleTypeId) : null;
            if (type == null)
            {
                try
                {
                    List<LIS_SAMPLE_TYPE> all = BackendDataWorker.Get<LIS_SAMPLE_TYPE>();
                    type = all != null ? all.FirstOrDefault(o => o != null && o.ID == sampleTypeId) : null;
                }
                catch (Exception ex)
                {
                    LogSystem.Warn(ex);
                }
            }
            return type;
        }

        /// <summary>Tra KQ máy theo barcode: thêm mã ống của mẫu đang chọn (cấu hình tắt: không đổi danh sách)</summary>
        private void AddTubeBarcodesForMachineResult(List<string> barcodes)
        {
            try
            {
                if (!LisConfigCFG.IsTubeBarcodeBySampleType || barcodes == null || this.rowSample == null)
                    return;
                List<TubeResultADO> tubes = this.GetSampleTubes(this.rowSample.ID);
                if (tubes == null) return;
                foreach (var tube in tubes)
                {
                    if (String.IsNullOrWhiteSpace(tube.Barcode) || barcodes.Contains(tube.Barcode)) continue;
                    barcodes.Add(tube.Barcode);
                }
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
            }
        }

        #endregion
    }
}
