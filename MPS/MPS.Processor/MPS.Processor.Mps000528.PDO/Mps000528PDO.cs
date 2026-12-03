/* IVT
 * @Project : hisnguonmo
 * Copyright (C) 2026 INVENTEC
 *
 * Việc 39336 - Cung ứng hàng hóa: mẫu in Đơn đặt hàng gửi nhà cung cấp.
 * Dùng để in và làm tệp đính kèm thư gửi nhà cung cấp (PTTK_39336 mục 4.2.3, C7).
 */
using MOS.EFMODEL.DataModels;
using MPS.ProcessorBase.Core;
using System;
using System.Collections.Generic;

namespace MPS.Processor.Mps000528.PDO
{
    public partial class Mps000528PDO : RDOBase
    {
        public const string printTypeCode = "Mps000528";

        /// <summary>
        /// Đơn đặt hàng (một nhà cung cấp, một kho)
        /// </summary>
        public V_HIS_SUPPLY_ORDER SupplyOrder { get; set; }

        public List<Mps000528DetailADO> Details { get; set; }

        public Mps000528PDO(V_HIS_SUPPLY_ORDER supplyOrder, List<Mps000528DetailADO> details)
        {
            try
            {
                this.SupplyOrder = supplyOrder;
                this.Details = details ?? new List<Mps000528DetailADO>();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }
    }
}
