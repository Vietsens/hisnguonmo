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
using System.Collections.Generic;

namespace HIS.Desktop.Plugins.SampleCollectionRoom.ADO
{
    // Mã ống theo loại mẫu (LIS.LIS_SAMPLE.TAKE_SAMPLE.IS_TUBE_BARCODE_BY_SAMPLE_TYPE).
    // Lớp JSON riêng của plugin, cùng tên trường với LisSampleGetTubesSDO / LisSampleTubeSDO phía LIS,
    // tên lớp khác để không trùng với LIS.SDO.dll khi LIB cập nhật bản mới.

    /// <summary>Input api/LisSample/GetTubes</summary>
    public class TubeGetInputADO
    {
        public List<long> SampleIds { get; set; }
    }

    /// <summary>Output api/LisSample/GetTubes: một ống đã cấp mã</summary>
    public class TubeResultADO
    {
        public long SampleId { get; set; }
        public string Barcode { get; set; }
        public bool IsMain { get; set; }
        public long SampleTypeId { get; set; }
        public List<string> ServiceCodes { get; set; }
    }
}
