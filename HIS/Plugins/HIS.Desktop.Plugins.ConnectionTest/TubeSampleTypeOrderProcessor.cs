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
using HIS.Desktop.Plugins.ConnectionTest.ADO;
using LIS.EFMODEL.DataModels;
using System;
using System.Collections.Generic;
using System.Linq;

namespace HIS.Desktop.Plugins.ConnectionTest
{
    /// <summary>
    /// Cây dịch vụ bên phải khi bật mã ống theo loại mẫu: xếp dịch vụ cha theo loại mẫu, trong cùng loại giữ thứ tự cũ
    /// (SERVICE_NUM_ORDER); chỉ số con giữ nguyên thứ tự và đi theo dịch vụ cha. Không chèn node nhóm.
    /// Hàm thuần để kiểm thử độc lập.
    /// </summary>
    internal static class TubeSampleTypeOrderProcessor
    {
        /// <summary>
        /// Xếp lại danh sách (đã xếp theo SERVICE_NUM_ORDER) theo loại mẫu và gán tên loại mẫu cho dòng dịch vụ.
        /// Thứ tự các loại mẫu = thứ tự xuất hiện đầu tiên; dịch vụ chưa khai (hoặc mã không khớp LIS) xếp cuối.
        /// </summary>
        /// <param name="list">Danh sách dòng cây (dòng dịch vụ IS_PARENT = 1 và chỉ số con PARENT_ID = CHILD_ID của cha)</param>
        /// <param name="sampleTypeByServiceCode">Mã dịch vụ -> loại mẫu LIS (null nếu chưa khai)</param>
        internal static List<TestLisResultADO> Order(List<TestLisResultADO> list, Dictionary<string, LIS_SAMPLE_TYPE> sampleTypeByServiceCode)
        {
            if (list == null || list.Count == 0 || sampleTypeByServiceCode == null)
                return list;

            // Mã dịch vụ của từng dòng: dòng cha lấy của chính nó, dòng con lấy của cha qua PARENT_ID
            Dictionary<string, string> serviceCodeByChildId = new Dictionary<string, string>();
            foreach (var item in list)
            {
                if (item != null && item.IS_PARENT == 1 && !String.IsNullOrEmpty(item.CHILD_ID) && !serviceCodeByChildId.ContainsKey(item.CHILD_ID))
                    serviceCodeByChildId.Add(item.CHILD_ID, item.SERVICE_CODE);
            }

            List<long> typeOrder = new List<long>();
            int[] ranks = new int[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                var item = list[i];
                ranks[i] = int.MaxValue;
                if (item == null) continue;

                string serviceCode = null;
                if (item.IS_PARENT == 1)
                    serviceCode = item.SERVICE_CODE;
                else if (!String.IsNullOrEmpty(item.PARENT_ID))
                    serviceCodeByChildId.TryGetValue(item.PARENT_ID, out serviceCode);
                if (String.IsNullOrEmpty(serviceCode))
                    serviceCode = item.SERVICE_CODE;

                LIS_SAMPLE_TYPE type = null;
                if (!String.IsNullOrEmpty(serviceCode))
                    sampleTypeByServiceCode.TryGetValue(serviceCode, out type);

                int rank = int.MaxValue;
                if (type != null)
                {
                    int pos = typeOrder.IndexOf(type.ID);
                    if (pos < 0)
                    {
                        typeOrder.Add(type.ID);
                        pos = typeOrder.Count - 1;
                    }
                    rank = pos;
                }
                ranks[i] = rank;

                if (item.IS_PARENT == 1)
                    item.TUBE_SAMPLE_TYPE_NAME = type != null ? type.SAMPLE_TYPE_NAME : null;
            }

            return Enumerable.Range(0, list.Count)
                .OrderBy(i => ranks[i])
                .ThenBy(i => i)
                .Select(i => list[i])
                .ToList();
        }

        /// <summary>Mã dịch vụ -> loại mẫu LIS: V_HIS_SERVICE.SAMPLE_TYPE_CODE đối chiếu mã với LIS_SAMPLE_TYPE</summary>
        internal static Dictionary<string, LIS_SAMPLE_TYPE> BuildSampleTypeByServiceCode(IEnumerable<string> serviceCodes, Dictionary<string, string> hisSampleTypeCodeByServiceCode, List<LIS_SAMPLE_TYPE> sampleTypes)
        {
            Dictionary<string, LIS_SAMPLE_TYPE> result = new Dictionary<string, LIS_SAMPLE_TYPE>();
            if (serviceCodes == null) return result;
            foreach (var code in serviceCodes)
            {
                if (String.IsNullOrEmpty(code) || result.ContainsKey(code)) continue;
                string hisCode = null;
                if (hisSampleTypeCodeByServiceCode != null)
                    hisSampleTypeCodeByServiceCode.TryGetValue(code, out hisCode);
                LIS_SAMPLE_TYPE type = null;
                if (!String.IsNullOrWhiteSpace(hisCode) && sampleTypes != null)
                {
                    string key = hisCode.Trim();
                    type = sampleTypes.FirstOrDefault(o => o != null && !String.IsNullOrWhiteSpace(o.SAMPLE_TYPE_CODE)
                        && String.Equals(o.SAMPLE_TYPE_CODE.Trim(), key, StringComparison.OrdinalIgnoreCase));
                }
                result.Add(code, type);
            }
            return result;
        }
    }
}
