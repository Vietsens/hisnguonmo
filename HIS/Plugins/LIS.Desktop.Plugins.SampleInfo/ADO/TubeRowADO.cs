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
    /// <summary>
    /// Một dòng của bảng "Danh sách ống" trên form Thông tin lấy mẫu.
    /// IsWarning = true: dòng cảnh báo cho 1 dịch vụ chưa khai loại mẫu (chọn loại mẫu ở cột Loại mẫu).
    /// </summary>
    public class TubeRowADO
    {
        public TubeRowADO()
        {
            this.ServiceCodes = new List<string>();
        }

        /// <summary>Cột "In": tích thì in tem của ống</summary>
        public bool IsPrint { get; set; }

        /// <summary>Loại mẫu của ống (LIS_SAMPLE_TYPE.ID). Dòng cảnh báo: loại mẫu người dùng chọn, mặc định trống</summary>
        public long? SampleTypeId { get; set; }

        public string SampleTypeCode { get; set; }

        public string SampleTypeName { get; set; }

        /// <summary>Tên loại ống trên danh mục loại mẫu (TUBE_TYPE_NAME)</summary>
        public string TubeTypeName { get; set; }

        /// <summary>Cột "Ống": TUBE_TYPE_NAME: AMOUNT</summary>
        public string TubeText { get; set; }

        /// <summary>Cột "Xét nghiệm": tên các dịch vụ, cách nhau dấu phẩy</summary>
        public string ServiceNames { get; set; }

        /// <summary>Cột "Mã ống": trống cho tới khi LIS cấp mã</summary>
        public string Barcode { get; set; }

        /// <summary>Ống chính (dùng barcode của mẫu)</summary>
        public bool IsMain { get; set; }

        public bool IsWarning { get; set; }

        /// <summary>Mã dịch vụ trong ống (dòng cảnh báo: đúng 1 mã)</summary>
        public List<string> ServiceCodes { get; set; }
    }
}
