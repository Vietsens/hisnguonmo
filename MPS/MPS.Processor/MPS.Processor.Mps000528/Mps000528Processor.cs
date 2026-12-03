/* IVT
 * @Project : hisnguonmo
 * Copyright (C) 2026 INVENTEC
 *
 * Việc 39336 - Cung ứng hàng hóa: Đơn đặt hàng gửi nhà cung cấp. Template: vùng "__Details__".
 */
using Inventec.Core;
using MOS.EFMODEL.DataModels;
using MPS.Processor.Mps000528.PDO;
using MPS.ProcessorBase.Core;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MPS.Processor.Mps000528
{
    public class Mps000528Processor : AbstractProcessor
    {
        Mps000528PDO rdo;

        public Mps000528Processor(CommonParam param, PrintData printData)
            : base(param, printData)
        {
            rdo = (Mps000528PDO)rdoBase;
        }

        public override bool ProcessData()
        {
            bool result = false;
            try
            {
                Inventec.Common.FlexCellExport.ProcessSingleTag singleTag = new Inventec.Common.FlexCellExport.ProcessSingleTag();
                Inventec.Common.FlexCellExport.ProcessObjectTag objectTag = new Inventec.Common.FlexCellExport.ProcessObjectTag();

                List<Mps000528DetailADO> details = rdo.Details != null ? rdo.Details.Where(o => o != null).ToList() : new List<Mps000528DetailADO>();
                details = details.OrderBy(o => o.IS_MATERIAL ? 1 : 0).ThenBy(o => o.TYPE_NAME).ToList();
                int stt = 1;
                foreach (Mps000528DetailADO d in details)
                {
                    d.STT = stt++;
                }

                this.SetSingleKeyPlus(details);
                store.ReadTemplate(System.IO.Path.GetFullPath(fileName));
                singleTag.ProcessData(store, singleValueDictionary);
                objectTag.AddObjectData(store, "Details", details);
                result = true;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            return result;
        }

        private void SetSingleKeyPlus(List<Mps000528DetailADO> details)
        {
            try
            {
                V_HIS_SUPPLY_ORDER o = rdo.SupplyOrder;
                if (o != null)
                {
                    SetSingleKey(new KeyValue(Mps000528ExtendSingleKey.ORDER_TIME_STR, o.ORDER_TIME.HasValue ? Inventec.Common.DateTime.Convert.TimeNumberToTimeString(o.ORDER_TIME.Value) : ""));
                    SetSingleKey(new KeyValue(Mps000528ExtendSingleKey.ORDER_DATE_SEPARATE_STR, DateSeparateString(o.ORDER_TIME)));
                }

                decimal sumPrice = details.Sum(d => d.TOTAL_PRICE);
                decimal sumVat = details.Sum(d => d.VAT_PRICE);
                decimal sumAll = details.Sum(d => d.TOTAL_PRICE_WITH_VAT);
                SetSingleKey(new KeyValue(Mps000528ExtendSingleKey.SUM_TOTAL_PRICE, sumPrice));
                SetSingleKey(new KeyValue(Mps000528ExtendSingleKey.SUM_VAT_PRICE, sumVat));
                SetSingleKey(new KeyValue(Mps000528ExtendSingleKey.SUM_TOTAL_PRICE_WITH_VAT, sumAll));
                SetSingleKey(new KeyValue(Mps000528ExtendSingleKey.SUM_TOTAL_PRICE_WITH_VAT_TEXT, MoneyToText(sumAll)));
                SetSingleKey(new KeyValue(Mps000528ExtendSingleKey.LINE_COUNT, details.Count));

                AddObjectKeyIntoListkey<V_HIS_SUPPLY_ORDER>(o);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private static string MoneyToText(decimal money)
        {
            try
            {
                string str = string.Format("{0:0.####}", Inventec.Common.Number.Convert.NumberToNumberRoundMax4(Math.Round(money, 0)));
                return Inventec.Common.String.Convert.UppercaseFirst(Inventec.Common.String.Convert.CurrencyToVneseStringNoUpcase(str));
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
            return "";
        }

        /// <summary>
        /// "Ngày dd tháng MM năm yyyy"
        /// </summary>
        private static string DateSeparateString(long? time)
        {
            if (!time.HasValue || time.Value < 10000000000000)
            {
                return "";
            }
            string s = time.Value.ToString();
            return "Ngày " + s.Substring(6, 2) + " tháng " + s.Substring(4, 2) + " năm " + s.Substring(0, 4);
        }

        public override string ProcessPrintLogData()
        {
            string log = "";
            try
            {
                if (rdo != null && rdo.SupplyOrder != null)
                {
                    log = "SUPPLY_ORDER_CODE: " + rdo.SupplyOrder.SUPPLY_ORDER_CODE;
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            return log;
        }
    }
}
