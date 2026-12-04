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
using MPS.ProcessorBase;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MPS.Processor.Mps000453
{
    class Mps000453ExtendSingleKey : CommonKey
    {
        internal const string DHST_LOGINNAME = "DHST_LOGINNAME";
        // Số thứ tự KSK (dùng chung 3 phiếu 452/453/516) — template đặt tag {KSK_NUMBER}
        internal const string KSK_NUMBER = "KSK_NUMBER";
        // ----- Kết luận theo bệnh (ICD-10) — lấy từ HIS_KSK_GENERAL (UC dùng chung mọi tab KSK) -----
        // GENERAL.CONCLUSION_ICD_TYPE: 1=Chưa phát hiện bất thường, 2=Chẩn đoán sơ bộ, 3=Chẩn đoán xác định
        internal const string CONCLUSION_ICD_NONE_X = "CONCLUSION_ICD_NONE_X";
        internal const string CONCLUSION_ICD_PRELIM_X = "CONCLUSION_ICD_PRELIM_X";
        internal const string CONCLUSION_ICD_FINAL_X = "CONCLUSION_ICD_FINAL_X";
        internal const string CONCLUSION_ICD_CODE = "CONCLUSION_ICD_CODE";
        internal const string CONCLUSION_ICD_NAME = "CONCLUSION_ICD_NAME";
        // ----- Ma ICD tien su - lay tu HIS_KSK_GENERAL (cum chon ICD dung chung moi tab KSK) -----
        // Moi nhom co 3 key: _CODE (ma), _NAME (ten), _FULL ("ma - ten" cho bieu mau chi co 1 o)
        internal const string HISTORY_FAMILY_ICD_CODE = "HISTORY_FAMILY_ICD_CODE";
        internal const string HISTORY_FAMILY_ICD_NAME = "HISTORY_FAMILY_ICD_NAME";
        internal const string HISTORY_FAMILY_ICD_FULL = "HISTORY_FAMILY_ICD_FULL";
        internal const string HISTORY_PERSONAL_ICD_CODE = "HISTORY_PERSONAL_ICD_CODE";
        internal const string HISTORY_PERSONAL_ICD_NAME = "HISTORY_PERSONAL_ICD_NAME";
        internal const string HISTORY_PERSONAL_ICD_FULL = "HISTORY_PERSONAL_ICD_FULL";
        internal const string OBSTETRIC_ICD_CODE = "OBSTETRIC_ICD_CODE";
        internal const string OBSTETRIC_ICD_NAME = "OBSTETRIC_ICD_NAME";
        internal const string OBSTETRIC_ICD_FULL = "OBSTETRIC_ICD_FULL";
        internal const string TREATING_ICD_CODE = "TREATING_ICD_CODE";
        internal const string TREATING_ICD_NAME = "TREATING_ICD_NAME";
        internal const string TREATING_ICD_FULL = "TREATING_ICD_FULL";
        // ----- Nguoi dua tre di kham (HIS_KSK_UNDER_EIGHTEEN) -----
        // Ma quan he -> text; _FULL ghep them phan "ghi ro" khi chon "Khac"
        internal const string ACCOMPANY_RELATIONSHIP_STR = "ACCOMPANY_RELATIONSHIP_STR";
        internal const string ACCOMPANY_RELATIONSHIP_FULL = "ACCOMPANY_RELATIONSHIP_FULL";
        // O tich tung loai quan he: ACCOMPANY_RELATIONSHIP_{ma}_X = "X" neu dung loai dang chon, "" neu khac
        // (1=Cha, 2=Me, 3=Ong/ba, 4=Anh/chi, 5=Ho hang, 6=Khac) — dat vao tung o vuong tren bieu mau
        internal const string ACCOMPANY_RELATIONSHIP_X_FORMAT = "ACCOMPANY_RELATIONSHIP_{0}_X";
        // ----- Ngay ket luan (HIS_KSK_GENERAL.CONCLUSION_TIME — o "Ngay ket luan" tab KSK duoi 18 tuoi) -----
        internal const string CONCLUSION_TIME_STR = "CONCLUSION_TIME_STR";                       // dd/MM/yyyy
        internal const string CONCLUSION_TIME_SEPARATE_STR = "CONCLUSION_TIME_SEPARATE_STR";     // Ngày dd tháng MM năm yyyy
        internal const string CONCLUSION_DAY = "CONCLUSION_DAY";
        internal const string CONCLUSION_MONTH = "CONCLUSION_MONTH";
        internal const string CONCLUSION_YEAR = "CONCLUSION_YEAR";
    }
}
