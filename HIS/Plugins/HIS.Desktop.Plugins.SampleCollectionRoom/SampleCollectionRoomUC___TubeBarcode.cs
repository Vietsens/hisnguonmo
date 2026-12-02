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
using HIS.Desktop.ApiConsumer;
using HIS.Desktop.LocalStorage.LocalData;
using HIS.Desktop.Plugins.SampleCollectionRoom.ADO;
using HIS.Desktop.Plugins.SampleCollectionRoom.Config;
using HIS.Desktop.Utility;
using Inventec.Common.Adapter;
using Inventec.Common.Logging;
using Inventec.Core;
using Inventec.Desktop.Common.Message;
using LIS.EFMODEL.DataModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace HIS.Desktop.Plugins.SampleCollectionRoom
{
    /// <summary>
    /// Mã ống theo loại mẫu (PTTK BV ĐK Điện Biên, Phần B mục 4.1.3). Chỉ chạy khi
    /// LIS.LIS_SAMPLE.TAKE_SAMPLE.IS_TUBE_BARCODE_BY_SAMPLE_TYPE = 1; tắt thì mọi hàm thoát ngay, không gọi API mới.
    /// In barcode với mẫu đã có mã ống: mở form Thông tin lấy mẫu để in theo ống; không in thêm tem chung sau form.
    /// </summary>
    public partial class SampleCollectionRoomUC : HIS.Desktop.Utility.UserControlBase
    {
        private const string URI_GET_TUBES = "api/LisSample/GetTubes";
        private const string MODULE_LINK_SAMPLE_INFO = "LIS.Desktop.Plugins.SampleInfo";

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
                    LogSystem.Warn("SampleCollectionRoom.GetTubes tra ve null. SampleId=" + sampleId);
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
        /// Gọi đầu onClickBtnPrintBarCode: mẫu (rowSample, hoặc dòng đang chọn) đã có mã ống thì mở form Thông tin lấy mẫu
        /// để chọn ống cần in, không in tem chung. Trả về false để chạy tiếp luồng cũ.
        /// </summary>
        private bool TryPrintBarcodeByTubes()
        {
            try
            {
                if (!LisConfigCFG.IsTubeBarcodeBySampleType)
                    return false;
                SampleListViewADO row = this.rowSample ?? (SampleListViewADO)gridViewSample.GetFocusedRow();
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
        private bool IsSampleHasTubesAfterSampleInfo(SampleListViewADO row)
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

        private void OpenSampleInfoForTubes(SampleListViewADO row)
        {
            WaitingManager.Hide();
            Inventec.Desktop.Common.Modules.Module moduleData = GlobalVariables.currentModuleRaws.Where(o => o.ModuleLink == MODULE_LINK_SAMPLE_INFO).FirstOrDefault();
            if (moduleData == null) throw new NullReferenceException("Not found module by ModuleLink = '" + MODULE_LINK_SAMPLE_INFO + "'");
            if (!moduleData.IsPlugin || moduleData.ExtensionInfo == null) throw new NullReferenceException("Module '" + MODULE_LINK_SAMPLE_INFO + "' is not plugins");

            List<object> listArgs = new List<object>();
            V_LIS_SAMPLE dataSend = new V_LIS_SAMPLE();
            Inventec.Common.Mapper.DataObjectMapper.Map<V_LIS_SAMPLE>(dataSend, row);
            listArgs.Add(dataSend);
            listArgs.Add(PluginInstance.GetModuleWithWorkingRoom(moduleData, this.currentModule.RoomId, this.currentModule.RoomTypeId));
            var extenceInstance = PluginInstance.GetPluginInstance(PluginInstance.GetModuleWithWorkingRoom(moduleData, this.currentModule.RoomId, this.currentModule.RoomTypeId), listArgs);
            if (extenceInstance == null) throw new ArgumentNullException("moduleData is null");
            ((Form)extenceInstance).ShowDialog();

            FillDataToGridControl();
            gridViewSample.RefreshData();
            WaitingManager.Hide();
        }
    }
}
