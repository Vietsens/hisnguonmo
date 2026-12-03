/* IVT
 * @Project : hisnguonmo
 * Copyright (C) 2026 INVENTEC
 */
using MPS.ProcessorBase;

namespace MPS.Processor.Mps000529
{
    /// <summary>
    /// Ngoài các khoá này, mọi trường của V_HIS_ANTICIPATE đều dùng được theo tên cột (ANTICIPATE_CODE, RECEIVE_MEDI_STOCK_NAME, REQUEST_USERNAME, ...)
    /// </summary>
    class Mps000529ExtendSingleKey : CommonKey
    {
        internal const string SUPPLY_PERIOD_STR = "SUPPLY_PERIOD_STR";
        internal const string SUBMIT_TIME_STR = "SUBMIT_TIME_STR";
        internal const string PHARMACY_CONFIRM_TIME_STR = "PHARMACY_CONFIRM_TIME_STR";
        internal const string SUPPLY_APPROVE_TIME_STR = "SUPPLY_APPROVE_TIME_STR";
        internal const string SUPPLY_APPROVE_DATE_SEPARATE_STR = "SUPPLY_APPROVE_DATE_SEPARATE_STR";
        internal const string SUM_TOTAL_PRICE = "SUM_TOTAL_PRICE";
        internal const string SUM_VAT_PRICE = "SUM_VAT_PRICE";
        internal const string SUM_TOTAL_PRICE_WITH_VAT = "SUM_TOTAL_PRICE_WITH_VAT";
        internal const string SUM_TOTAL_PRICE_WITH_VAT_TEXT = "SUM_TOTAL_PRICE_WITH_VAT_TEXT";
        internal const string LINE_COUNT = "LINE_COUNT";
        internal const string SUPPLIER_COUNT = "SUPPLIER_COUNT";
    }
}
