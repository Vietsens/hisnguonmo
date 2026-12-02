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
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HIS.Desktop.Plugins.ConnectionTest.ADO
{
    public class TestLisResultADO : MOS.EFMODEL.DataModels.V_HIS_TEST_INDEX
    {
        public TestLisResultADO()
        {

        }

        public TestLisResultADO(MOS.EFMODEL.DataModels.V_HIS_TEST_INDEX data)
        {
            Inventec.Common.Mapper.DataObjectMapper.Map<TestLisResultADO>(this, data);
        }
        public int? STT { get; set; }
        public long IS_PARENT { get; set; }
        public long HAS_ONE_CHILD { get; set; }
        public string VALUE_RANGE { get; set; }
        public long? LEVEL { get; set; }
        //public string SERVICE_UNIT_NAME { get; set; }
        public string SAMPLE_SERVICE_STT_CODE { get; set; }
        public long? SAMPLE_SERVICE_STT_ID { get; set; }
        public string SAMPLE_SERVICE_STT_NAME { get; set; }
        public long? SAMPLE_ID { get; set; }
        public long? SAMPLE_STT_ID { get; set; }
        public long? LIS_RESULT_ID { get; set; }
        public long? SAMPLE_SERVICE_ID { get; set; }
        public short? Item_Edit_Value { get; set; }
        public long? MACHINE_ID { get; set; }
        public long? MACHINE_ID_OLD { get; set; }
        public string PARENT_ID { get; set; }
        public string DESCRIPTION { get; set; }
        public string CHILD_ID { get; set; }
        public decimal? MIN_VALUE { get; set; }
        public decimal? MAX_VALUE { get; set; }
        public string NOTE { get; set; }
        public short? IS_RETURN_RESULT { get; set; }
        public decimal? VALUE { get; set; }
        public bool? IS_NORMAL { get; set; }
        public bool? IS_LOWER { get; set; }
        public bool? IS_HIGHER { get; set; }
        public short? IS_NO_EXECUTE { get; set; }
        public short? IS_CONFIRM_NO_EXCUTE { get; set; }
        public long? SERVICE_NUM_ORDER { get; set; }
        public decimal? APPOINTMENT_TIME { get; set; }
        public string OLD_VALUE { get; set; }
        public short? IS_RUN_AGAIN { get; set; }
        public short? IS_RUNNING { get; set; }
        public bool? RERUN { get; set; }
        public long? SERVICE_RESULT_ID { get; set; }
        public string RESULT_DESCRIPTION { get; set; }

        /// <summary>
        /// Cột "Loại mẫu" ở dòng dịch vụ (mã ống theo loại mẫu): tên loại mẫu LIS của dịch vụ theo Danh mục DVKT.
        /// Chỉ điền khi LIS.LIS_SAMPLE.TAKE_SAMPLE.IS_TUBE_BARCODE_BY_SAMPLE_TYPE = 1.
        /// </summary>
        public string TUBE_SAMPLE_TYPE_NAME { get; set; }

        /// <summary>
        /// KQ từ máy - kết quả từ máy xét nghiệm.
        /// Chỉ điền khi config HIS.Desktop.Plugins.ConnectionTest.IsResultLisMachine = 1:
        /// lấy VALUE của chỉ số máy (V_LIS_MACHINE_INDEX_RESULT) map sang chỉ số xét nghiệm
        /// theo LIS_TEST_INDEX_MAP (MACHINE_INDEX_CODE -> TEST_INDEX_CODE).
        /// </summary>
        public string MACHINE_RESULT_VALUE { get; set; }

        public string ADDRESS { get; set; }

        public long? PATIENT_TYPE_ID_BY_SERE_SERV { get; set; }

        /// <summary>
        /// Người duyệt KQ — LIS_SAMPLE_SERVICE.SERVICE_APPROVER_USERNAME của dịch vụ, chỉ gán cho dòng dịch vụ.
        /// </summary>
        public string RESULT_APPROVER_USERNAME { get; set; }

        /// <summary>
        /// TG duyệt — LIS_SAMPLE_SERVICE.SERVICE_APPROVE_TIME của dịch vụ, dạng dd/MM/yyyy HH:mm, chỉ gán cho dòng dịch vụ.
        /// </summary>
        public string RESULT_APPROVE_TIME_STR { get; set; }

        /// <summary>
        /// Dịch vụ của dòng đã được duyệt kết quả (gán cho cả dòng dịch vụ và dòng chỉ số) -> khóa ô kết quả.
        /// </summary>
        public bool IS_SERVICE_APPROVED { get; set; }
    }
}
