/* IVT
 * @Project : hisnguonmo
 * Copyright (C) 2026 INVENTEC
 *
 * Việc 39336 - Cung ứng hàng hóa: mẫu in Phiếu dự trù cung ứng (sau duyệt).
 * Nhóm theo nhà cung cấp, tiền tính theo số lượng duyệt (PTTK_39336 BR05, Q09).
 */
using MOS.EFMODEL.DataModels;
using MPS.ProcessorBase.Core;
using System;
using System.Collections.Generic;

namespace MPS.Processor.Mps000529.PDO
{
    public partial class Mps000529PDO : RDOBase
    {
        public const string printTypeCode = "Mps000529";

        /// <summary>
        /// Phiếu dự trù cung ứng (HIS_ANTICIPATE có SUPPLY_STT)
        /// </summary>
        public V_HIS_ANTICIPATE Anticipate { get; set; }

        /// <summary>
        /// Các dòng của phiếu (thuốc + vật tư). Dòng chưa chọn nhà cung cấp: SUPPLIER_ID = null
        /// </summary>
        public List<Mps000529LineADO> Lines { get; set; }

        public Mps000529PDO(V_HIS_ANTICIPATE anticipate, List<Mps000529LineADO> lines)
        {
            try
            {
                this.Anticipate = anticipate;
                this.Lines = lines ?? new List<Mps000529LineADO>();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }
    }
}
