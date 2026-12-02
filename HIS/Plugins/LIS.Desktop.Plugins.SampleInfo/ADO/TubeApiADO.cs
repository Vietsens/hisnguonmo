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

namespace LIS.Desktop.Plugins.SampleInfo.ADO
{
    // Mã ống theo loại mẫu (LIS.LIS_SAMPLE.TAKE_SAMPLE.IS_TUBE_BARCODE_BY_SAMPLE_TYPE).
    // Lớp JSON riêng của plugin, cùng tên trường với SDO phía LIS (LisSampleSetTubesSDO, LisSampleTubeGroupSDO,
    // LisSampleTubeSDO, LisSampleGetTubesSDO) để không phụ thuộc bản LIS.SDO.dll trong LIB.
    // Đặt tên lớp khác SDO phía LIS để khi LIB cập nhật LIS.SDO.dll mới cũng không trùng tên với "using LIS.SDO;".

    /// <summary>Input api/LisSample/SetTubes</summary>
    public class TubeSetInputADO
    {
        public long SampleId { get; set; }
        public long MainSampleTypeId { get; set; }
        public List<TubeGroupInputADO> Groups { get; set; }
    }

    /// <summary>Một nhóm ống trong input api/LisSample/SetTubes</summary>
    public class TubeGroupInputADO
    {
        public long SampleTypeId { get; set; }
        public List<string> ServiceCodes { get; set; }
    }

    /// <summary>Input api/LisSample/GetTubes</summary>
    public class TubeGetInputADO
    {
        public List<long> SampleIds { get; set; }
    }

    /// <summary>Output api/LisSample/SetTubes, api/LisSample/GetTubes: một ống đã cấp mã</summary>
    public class TubeResultADO
    {
        public long SampleId { get; set; }
        public string Barcode { get; set; }
        public bool IsMain { get; set; }
        public long SampleTypeId { get; set; }
        public List<string> ServiceCodes { get; set; }
    }
}
