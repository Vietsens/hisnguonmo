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
using LIS.Desktop.Plugins.SampleInfo.ADO;
using LIS.EFMODEL.DataModels;
using System;
using System.Collections.Generic;
using System.Linq;

namespace LIS.Desktop.Plugins.SampleInfo
{
    /// <summary>
    /// Kết quả gom dịch vụ của mẫu thành các ống theo loại mẫu.
    /// </summary>
    internal class TubeBuildResult
    {
        internal TubeBuildResult()
        {
            this.Rows = new List<TubeRowADO>();
        }

        /// <summary>Các dòng của bảng Danh sách ống: các ống trước, các dòng cảnh báo (dịch vụ chưa khai loại mẫu) sau</summary>
        internal List<TubeRowADO> Rows { get; set; }

        /// <summary>Loại mẫu của ống chính</summary>
        internal long? MainSampleTypeId { get; set; }

        /// <summary>Số ống (không tính dòng cảnh báo)</summary>
        internal int GroupCount { get { return this.Rows.Count(o => !o.IsWarning); } }

        /// <summary>Số dịch vụ chưa khai loại mẫu (chưa chọn tay)</summary>
        internal int WarningCount { get { return this.Rows.Count(o => o.IsWarning); } }

        /// <summary>Loại mẫu ống chính có nằm trong các ống không</summary>
        internal bool IsMainInGroups
        {
            get { return this.MainSampleTypeId.HasValue && this.Rows.Any(o => !o.IsWarning && o.SampleTypeId == this.MainSampleTypeId); }
        }

        /// <summary>Có dịch vụ nằm trong ống mà LIS chưa cấp mã (dịch vụ mới, ống mới) -> cần gọi SetTubes</summary>
        internal bool HasServiceWithoutTube { get; set; }
    }

    /// <summary>
    /// Gom dịch vụ của mẫu thành ống theo loại mẫu (PTTK mã ống theo loại mẫu, R2-R4, R6).
    /// Hàm thuần, không gọi API, để kiểm thử được độc lập.
    /// </summary>
    internal static class TubeGroupingProcessor
    {
        internal const string WARNING_PREFIX = "Chưa khai loại mẫu: ";

        /// <summary>
        /// Gom dịch vụ thành ống. Thứ tự ưu tiên loại mẫu của 1 dịch vụ:
        /// (1) ống LIS đã cấp (giữ mã, không phụ thuộc danh mục bị sửa sau); (2) loại mẫu người dùng chọn tay;
        /// (3) Danh mục DVKT: V_HIS_SERVICE.SAMPLE_TYPE_CODE đối chiếu mã với LIS_SAMPLE_TYPE.
        /// Không xác định được thì: chế độ máy quét dồn vào ống chính, ngược lại thành dòng cảnh báo.
        /// </summary>
        /// <param name="services">Dịch vụ của mẫu (api/LisSampleService/Get)</param>
        /// <param name="hisSampleTypeCodeByServiceCode">Mã dịch vụ -> V_HIS_SERVICE.SAMPLE_TYPE_CODE</param>
        /// <param name="sampleTypes">Danh mục loại mẫu LIS (để đối chiếu mã và lấy tên, loại ống)</param>
        /// <param name="sampleTypeById">Tra loại mẫu theo ID khi không có trong sampleTypes (loại mẫu đã khóa), có thể null</param>
        /// <param name="existingTubes">Ống LIS đã cấp của mẫu (api/LisSample/GetTubes), có thể null</param>
        /// <param name="manualSampleTypeByServiceCode">Loại mẫu người dùng chọn tay cho dịch vụ chưa khai, có thể null</param>
        /// <param name="requestedMainSampleTypeId">Loại mẫu ống chính đang chọn trên form; null = nhóm đầu tiên</param>
        /// <param name="isScanMode">Chế độ máy quét: không hỏi, dịch vụ chưa khai dồn vào ống chính</param>
        /// <param name="previousPrintState">Trạng thái cột In trước đó theo loại mẫu (giữ khi dựng lại bảng), có thể null</param>
        internal static TubeBuildResult Build(
            List<LIS_SAMPLE_SERVICE> services,
            Dictionary<string, string> hisSampleTypeCodeByServiceCode,
            List<LIS_SAMPLE_TYPE> sampleTypes,
            Func<long, LIS_SAMPLE_TYPE> sampleTypeById,
            List<TubeResultADO> existingTubes,
            Dictionary<string, long> manualSampleTypeByServiceCode,
            long? requestedMainSampleTypeId,
            bool isScanMode,
            Dictionary<long, bool> previousPrintState)
        {
            TubeBuildResult result = new TubeBuildResult();
            List<LIS_SAMPLE_SERVICE> activeServices = GetActiveServices(services);
            if (activeServices.Count == 0)
                return result;

            List<LIS_SAMPLE_TYPE> types = sampleTypes ?? new List<LIS_SAMPLE_TYPE>();
            // Chỉ loại mẫu đang hoạt động mới được gán cho dịch vụ chưa có ống (LIS kiểm tra khi cấp mã)
            List<LIS_SAMPLE_TYPE> activeTypes = types.Where(o => o != null && o.IS_ACTIVE == 1).ToList();
            Dictionary<string, TubeResultADO> tubeByServiceCode = new Dictionary<string, TubeResultADO>();
            TubeResultADO existingMain = null;
            if (existingTubes != null)
            {
                foreach (var tube in existingTubes)
                {
                    if (tube == null) continue;
                    if (tube.IsMain && existingMain == null) existingMain = tube;
                    if (tube.ServiceCodes == null) continue;
                    foreach (var code in tube.ServiceCodes)
                    {
                        if (!String.IsNullOrWhiteSpace(code) && !tubeByServiceCode.ContainsKey(code))
                            tubeByServiceCode.Add(code, tube);
                    }
                }
            }

            // Loại mẫu theo từng dịch vụ, giữ thứ tự xuất hiện của nhóm
            List<long> groupOrder = new List<long>();
            Dictionary<long, List<LIS_SAMPLE_SERVICE>> groups = new Dictionary<long, List<LIS_SAMPLE_SERVICE>>();
            List<LIS_SAMPLE_SERVICE> unassigned = new List<LIS_SAMPLE_SERVICE>();
            foreach (var service in activeServices)
            {
                long? sampleTypeId = null;
                TubeResultADO tube;
                long manualId;
                if (tubeByServiceCode.TryGetValue(service.SERVICE_CODE, out tube) && tube.SampleTypeId > 0)
                {
                    sampleTypeId = tube.SampleTypeId;
                }
                else if (manualSampleTypeByServiceCode != null && manualSampleTypeByServiceCode.TryGetValue(service.SERVICE_CODE, out manualId)
                    && manualId > 0 && activeTypes.Any(o => o.ID == manualId))
                {
                    sampleTypeId = manualId;
                }
                else
                {
                    string hisCode = null;
                    if (hisSampleTypeCodeByServiceCode != null)
                        hisSampleTypeCodeByServiceCode.TryGetValue(service.SERVICE_CODE, out hisCode);
                    LIS_SAMPLE_TYPE matched = FindSampleTypeByCode(activeTypes, hisCode);
                    if (matched != null)
                        sampleTypeId = matched.ID;
                }

                if (sampleTypeId.HasValue)
                    AddToGroup(groups, groupOrder, sampleTypeId.Value, service);
                else
                    unassigned.Add(service);
            }

            // Ống chính: ống LIS đã cấp > loại mẫu đang chọn trên form > nhóm đầu tiên
            long? mainId = null;
            if (existingMain != null && existingMain.SampleTypeId > 0)
                mainId = existingMain.SampleTypeId;
            else if (requestedMainSampleTypeId.HasValue && requestedMainSampleTypeId.Value > 0)
                mainId = requestedMainSampleTypeId;
            else if (groupOrder.Count > 0)
                mainId = groupOrder[0];
            result.MainSampleTypeId = mainId;

            // Chế độ máy quét: không hỏi, dịch vụ chưa khai dồn vào ống chính
            if (isScanMode && mainId.HasValue && unassigned.Count > 0)
            {
                foreach (var service in unassigned)
                    AddToGroup(groups, groupOrder, mainId.Value, service);
                unassigned.Clear();
            }

            // Mẫu đã có ống: ống chính lên đầu bảng
            if (existingMain != null && mainId.HasValue && groupOrder.Contains(mainId.Value))
            {
                groupOrder.Remove(mainId.Value);
                groupOrder.Insert(0, mainId.Value);
            }

            foreach (var typeId in groupOrder)
            {
                List<LIS_SAMPLE_SERVICE> groupServices = groups[typeId];
                LIS_SAMPLE_TYPE type = FindSampleTypeById(types, sampleTypeById, typeId);
                TubeRowADO row = new TubeRowADO();
                row.SampleTypeId = typeId;
                row.SampleTypeCode = type != null ? type.SAMPLE_TYPE_CODE : null;
                row.SampleTypeName = type != null ? type.SAMPLE_TYPE_NAME : null;
                row.TubeTypeName = type != null ? type.TUBE_TYPE_NAME : null;
                row.TubeText = GetTubeText(type);
                row.ServiceCodes = groupServices.Select(o => o.SERVICE_CODE).ToList();
                row.ServiceNames = String.Join(", ", groupServices.Select(o => o.SERVICE_NAME ?? o.SERVICE_CODE));
                row.IsMain = mainId.HasValue && typeId == mainId.Value;
                bool printState;
                row.IsPrint = (previousPrintState != null && previousPrintState.TryGetValue(typeId, out printState)) ? printState : true;

                // Mã ống đã cấp của nhóm (cùng loại mẫu)
                TubeResultADO existing = existingTubes != null
                    ? existingTubes.FirstOrDefault(o => o != null && o.SampleTypeId == typeId && !String.IsNullOrWhiteSpace(o.Barcode))
                    : null;
                row.Barcode = existing != null ? existing.Barcode : null;

                if (groupServices.Any(o => !tubeByServiceCode.ContainsKey(o.SERVICE_CODE)))
                    result.HasServiceWithoutTube = true;
                result.Rows.Add(row);
            }

            foreach (var service in unassigned)
            {
                TubeRowADO row = new TubeRowADO();
                row.IsWarning = true;
                row.IsPrint = false;
                row.SampleTypeId = null;
                row.ServiceCodes = new List<string> { service.SERVICE_CODE };
                row.ServiceNames = WARNING_PREFIX + (service.SERVICE_NAME ?? service.SERVICE_CODE);
                result.Rows.Add(row);
            }
            return result;
        }

        /// <summary>Danh sách ống gửi api/LisSample/SetTubes (bỏ dòng cảnh báo)</summary>
        internal static List<TubeGroupInputADO> BuildGroupInputs(TubeBuildResult build)
        {
            List<TubeGroupInputADO> result = new List<TubeGroupInputADO>();
            if (build == null) return result;
            foreach (var row in build.Rows.Where(o => !o.IsWarning && o.SampleTypeId.HasValue))
            {
                TubeGroupInputADO group = new TubeGroupInputADO();
                group.SampleTypeId = row.SampleTypeId.Value;
                group.ServiceCodes = row.ServiceCodes.ToList();
                result.Add(group);
            }
            return result;
        }

        /// <summary>
        /// Dữ liệu tem của 1 ống: clone V_LIS_SAMPLE, thay barcode bằng mã ống, thay mã, tên loại mẫu và loại ống của ống.
        /// </summary>
        internal static V_LIS_SAMPLE BuildTubeLabelSample(V_LIS_SAMPLE source, TubeRowADO tube)
        {
            V_LIS_SAMPLE result = new V_LIS_SAMPLE();
            if (source != null)
                Inventec.Common.Mapper.DataObjectMapper.Map<V_LIS_SAMPLE>(result, source);
            if (tube != null)
            {
                if (!String.IsNullOrWhiteSpace(tube.Barcode))
                    result.BARCODE = tube.Barcode;
                result.SAMPLE_TYPE_ID = tube.SampleTypeId;
                result.SAMPLE_TYPE_CODE = tube.SampleTypeCode;
                result.SAMPLE_TYPE_NAME = tube.SampleTypeName;
                result.TUBE_TYPE_NAME = tube.TubeTypeName;
            }
            return result;
        }

        /// <summary>Danh sách dịch vụ trên tem của 1 ống: chỉ dịch vụ thuộc ống, giữ thứ tự gốc</summary>
        internal static List<V_LIS_SAMPLE_SERVICE> FilterServicesForTube(List<V_LIS_SAMPLE_SERVICE> sampleServices, TubeRowADO tube)
        {
            List<V_LIS_SAMPLE_SERVICE> result = new List<V_LIS_SAMPLE_SERVICE>();
            if (sampleServices == null || tube == null || tube.ServiceCodes == null) return result;
            HashSet<string> codes = new HashSet<string>(tube.ServiceCodes.Where(o => !String.IsNullOrWhiteSpace(o)));
            foreach (var item in sampleServices)
            {
                if (item == null || String.IsNullOrWhiteSpace(item.SERVICE_CODE) || !codes.Contains(item.SERVICE_CODE)) continue;
                V_LIS_SAMPLE_SERVICE copy = new V_LIS_SAMPLE_SERVICE();
                Inventec.Common.Mapper.DataObjectMapper.Map<V_LIS_SAMPLE_SERVICE>(copy, item);
                if (!String.IsNullOrWhiteSpace(tube.Barcode))
                    copy.BARCODE = tube.Barcode;
                result.Add(copy);
            }
            return result;
        }

        internal static string GetTubeText(LIS_SAMPLE_TYPE type)
        {
            // Cùng định dạng ô "Ống bệnh phẩm" (cboSampleType_EditValueChanged)
            if (type == null || String.IsNullOrEmpty(type.TUBE_TYPE_NAME)) return null;
            return type.TUBE_TYPE_NAME + ": " + type.AMOUNT;
        }

        internal static LIS_SAMPLE_TYPE FindSampleTypeByCode(List<LIS_SAMPLE_TYPE> sampleTypes, string code)
        {
            if (sampleTypes == null || String.IsNullOrWhiteSpace(code)) return null;
            string key = code.Trim();
            return sampleTypes.FirstOrDefault(o => o != null && !String.IsNullOrWhiteSpace(o.SAMPLE_TYPE_CODE)
                && String.Equals(o.SAMPLE_TYPE_CODE.Trim(), key, StringComparison.OrdinalIgnoreCase));
        }

        private static LIS_SAMPLE_TYPE FindSampleTypeById(List<LIS_SAMPLE_TYPE> sampleTypes, Func<long, LIS_SAMPLE_TYPE> sampleTypeById, long id)
        {
            LIS_SAMPLE_TYPE type = sampleTypes != null ? sampleTypes.FirstOrDefault(o => o != null && o.ID == id) : null;
            if (type == null && sampleTypeById != null)
            {
                try
                {
                    type = sampleTypeById(id);
                }
                catch (Exception ex)
                {
                    Inventec.Common.Logging.LogSystem.Warn(ex);
                }
            }
            return type;
        }

        private static List<LIS_SAMPLE_SERVICE> GetActiveServices(List<LIS_SAMPLE_SERVICE> services)
        {
            List<LIS_SAMPLE_SERVICE> result = new List<LIS_SAMPLE_SERVICE>();
            if (services == null) return result;
            HashSet<string> codes = new HashSet<string>();
            // Dịch vụ không thực hiện (IS_NO_EXECUTE = 1) không thuộc ống nào, không lên tem
            var ordered = services
                .Where(o => o != null && !String.IsNullOrWhiteSpace(o.SERVICE_CODE) && o.IS_ACTIVE != 0 && o.IS_DELETE != 1 && o.IS_NO_EXECUTE != 1)
                .OrderBy(o => o.SERVICE_NUM_ORDER.HasValue ? 0 : 1)
                .ThenBy(o => o.SERVICE_NUM_ORDER)
                .ThenBy(o => o.ID);
            foreach (var item in ordered)
            {
                if (codes.Add(item.SERVICE_CODE))
                    result.Add(item);
            }
            return result;
        }

        private static void AddToGroup(Dictionary<long, List<LIS_SAMPLE_SERVICE>> groups, List<long> groupOrder, long sampleTypeId, LIS_SAMPLE_SERVICE service)
        {
            List<LIS_SAMPLE_SERVICE> list;
            if (!groups.TryGetValue(sampleTypeId, out list))
            {
                list = new List<LIS_SAMPLE_SERVICE>();
                groups.Add(sampleTypeId, list);
                groupOrder.Add(sampleTypeId);
            }
            list.Add(service);
        }
    }
}
