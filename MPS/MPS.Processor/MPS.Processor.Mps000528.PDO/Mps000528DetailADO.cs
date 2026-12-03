/* IVT
 * @Project : hisnguonmo
 * Copyright (C) 2026 INVENTEC
 */
using System;

namespace MPS.Processor.Mps000528.PDO
{
    /// <summary>
    /// Một dòng của Đơn đặt hàng (HIS_SUPPLY_ORDER_DETAIL). Số lượng AMOUNT theo đơn vị tính;
    /// IMP_UNIT_AMOUNT/IMP_UNIT_NAME theo đơn vị nhập (nếu mặt hàng có). Bộ xử lý tự đánh STT
    /// </summary>
    public class Mps000528DetailADO
    {
        public int STT { get; set; }

        public bool IS_MATERIAL { get; set; }

        /// <summary>
        /// "Thuốc" / "Vật tư"
        /// </summary>
        public string KIND_NAME { get; set; }

        public string TYPE_CODE { get; set; }
        public string TYPE_NAME { get; set; }
        public string SERVICE_UNIT_NAME { get; set; }
        public string CONCENTRA { get; set; }
        public string PACKING_TYPE_NAME { get; set; }

        /// <summary>
        /// Quy cách đóng gói, không có thì hàm lượng
        /// </summary>
        public string PACKING
        {
            get { return !String.IsNullOrWhiteSpace(this.PACKING_TYPE_NAME) ? this.PACKING_TYPE_NAME : this.CONCENTRA; }
        }

        /// <summary>
        /// Số lượng theo đơn vị tính
        /// </summary>
        public decimal AMOUNT { get; set; }

        public string IMP_UNIT_NAME { get; set; }
        public decimal? IMP_UNIT_AMOUNT { get; set; }

        /// <summary>
        /// Số lượng hiển thị: theo đơn vị nhập kèm quy đổi khi có, không thì theo đơn vị tính
        /// </summary>
        public string AMOUNT_DISPLAY
        {
            get
            {
                if (this.IMP_UNIT_AMOUNT.HasValue && !String.IsNullOrWhiteSpace(this.IMP_UNIT_NAME))
                {
                    return this.IMP_UNIT_AMOUNT.Value.ToString("#,##0.####") + " " + this.IMP_UNIT_NAME
                        + " (" + this.AMOUNT.ToString("#,##0.####") + " " + this.SERVICE_UNIT_NAME + ")";
                }
                return this.AMOUNT.ToString("#,##0.####") + " " + this.SERVICE_UNIT_NAME;
            }
        }

        /// <summary>
        /// Đơn giá theo đơn vị tính
        /// </summary>
        public decimal? IMP_PRICE { get; set; }

        /// <summary>
        /// Tỷ lệ VAT như lưu trong DB (0.1 = 10%)
        /// </summary>
        public decimal? IMP_VAT_RATIO { get; set; }

        public decimal? VAT_PERCENT
        {
            get { return this.IMP_VAT_RATIO.HasValue ? (decimal?)(this.IMP_VAT_RATIO.Value * 100) : null; }
        }

        public decimal TOTAL_PRICE
        {
            get { return Math.Round(this.AMOUNT * (this.IMP_PRICE ?? 0), 4); }
        }

        public decimal VAT_PRICE
        {
            get { return Math.Round(this.TOTAL_PRICE * (this.IMP_VAT_RATIO ?? 0), 4); }
        }

        public decimal TOTAL_PRICE_WITH_VAT
        {
            get { return this.TOTAL_PRICE + this.VAT_PRICE; }
        }
    }
}
