/* IVT
 * @Project : hisnguonmo
 * Copyright (C) 2026 INVENTEC
 */
using System;

namespace MPS.Processor.Mps000529.PDO
{
    /// <summary>
    /// Một dòng của Phiếu dự trù cung ứng. Máy trạm điền sẵn; bộ xử lý tự đánh STT và tính tiền
    /// </summary>
    public class Mps000529LineADO
    {
        /// <summary>
        /// Khoá nhóm nhà cung cấp (= SUPPLIER_ID, 0 khi chưa chọn). Bộ xử lý gán
        /// </summary>
        public long SUPPLIER_KEY { get; set; }

        /// <summary>
        /// STT trong nhóm nhà cung cấp. Bộ xử lý gán
        /// </summary>
        public int STT { get; set; }

        public long? SUPPLIER_ID { get; set; }
        public string SUPPLIER_CODE { get; set; }
        public string SUPPLIER_NAME { get; set; }

        public bool IS_MATERIAL { get; set; }

        /// <summary>
        /// "Thuốc" / "Vật tư"
        /// </summary>
        public string KIND_NAME { get; set; }

        public string TYPE_CODE { get; set; }
        public string TYPE_NAME { get; set; }
        public string SERVICE_UNIT_NAME { get; set; }

        /// <summary>
        /// Quy cách đóng gói (hoặc hàm lượng khi không có quy cách)
        /// </summary>
        public string PACKING { get; set; }

        /// <summary>
        /// Số lượng xin
        /// </summary>
        public decimal? AMOUNT { get; set; }

        /// <summary>
        /// Số lượng duyệt
        /// </summary>
        public decimal? APPROVAL_AMOUNT { get; set; }

        public decimal? IMP_PRICE { get; set; }

        /// <summary>
        /// Tỷ lệ VAT như lưu trong DB (0.1 = 10%)
        /// </summary>
        public decimal? IMP_VAT_RATIO { get; set; }

        public string NOTE { get; set; }

        public decimal? VAT_PERCENT
        {
            get { return this.IMP_VAT_RATIO.HasValue ? (decimal?)(this.IMP_VAT_RATIO.Value * 100) : null; }
        }

        /// <summary>
        /// Tiền theo số lượng duyệt (BR05). Dòng duyệt 0 vẫn in, tiền 0 (Q09)
        /// </summary>
        public decimal TOTAL_PRICE
        {
            get { return Math.Round((this.APPROVAL_AMOUNT ?? 0) * (this.IMP_PRICE ?? 0), 4); }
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
