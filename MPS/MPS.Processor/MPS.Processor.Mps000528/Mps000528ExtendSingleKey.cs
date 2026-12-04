/* IVT
 * @Project : hisnguonmo
 * Copyright (C) 2026 INVENTEC
 */
using MPS.ProcessorBase;

namespace MPS.Processor.Mps000528
{
    /// <summary>
    /// Ngoài các khoá này, mọi trường của V_HIS_SUPPLY_ORDER đều dùng được theo tên cột
    /// (SUPPLY_ORDER_CODE, MEDI_STOCK_NAME, SUPPLIER_NAME, SUPPLIER_ADDRESS, SUPPLIER_PHONE, SUPPLIER_EMAIL, SUPPLIER_TAX_CODE, ORDER_USERNAME, DESCRIPTION, ...)
    /// </summary>
    class Mps000528ExtendSingleKey : CommonKey
    {
        internal const string ORDER_TIME_STR = "ORDER_TIME_STR";
        internal const string ORDER_DATE_SEPARATE_STR = "ORDER_DATE_SEPARATE_STR";
        internal const string SUM_TOTAL_PRICE = "SUM_TOTAL_PRICE";
        internal const string SUM_VAT_PRICE = "SUM_VAT_PRICE";
        internal const string SUM_TOTAL_PRICE_WITH_VAT = "SUM_TOTAL_PRICE_WITH_VAT";
        internal const string SUM_TOTAL_PRICE_WITH_VAT_TEXT = "SUM_TOTAL_PRICE_WITH_VAT_TEXT";
        internal const string LINE_COUNT = "LINE_COUNT";
    }
}
