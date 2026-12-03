/* IVT
 * @Project : hisnguonmo
 * Copyright (C) 2026 INVENTEC
 *
 * Việc 39336 - Cung ứng hàng hóa: Phiếu dự trù cung ứng (sau duyệt).
 * Template: vùng "__Suppliers__" (nhóm nhà cung cấp) chứa vùng "__Lines__" (dòng hàng), nối theo SUPPLIER_KEY.
 */
using Inventec.Core;
using MOS.EFMODEL.DataModels;
using MPS.Processor.Mps000529.PDO;
using MPS.ProcessorBase.Core;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MPS.Processor.Mps000529
{
    public class Mps000529Processor : AbstractProcessor
    {
        private const string NO_SUPPLIER_NAME = "(Chưa chọn nhà cung cấp)";

        Mps000529PDO rdo;

        public Mps000529Processor(CommonParam param, PrintData printData)
            : base(param, printData)
        {
            rdo = (Mps000529PDO)rdoBase;
        }

        public override bool ProcessData()
        {
            bool result = false;
            try
            {
                Inventec.Common.FlexCellExport.ProcessSingleTag singleTag = new Inventec.Common.FlexCellExport.ProcessSingleTag();
                Inventec.Common.FlexCellExport.ProcessObjectTag objectTag = new Inventec.Common.FlexCellExport.ProcessObjectTag();

                List<Mps000529LineADO> lines = this.PrepareLines();
                List<Mps000529SupplierADO> suppliers = this.BuildSuppliers(lines);

                this.SetSingleKeyPlus(lines);
                store.ReadTemplate(System.IO.Path.GetFullPath(fileName));
                singleTag.ProcessData(store, singleValueDictionary);
                objectTag.AddObjectData(store, "Suppliers", suppliers);
                objectTag.AddObjectData(store, "Lines", lines);
                objectTag.AddRelationship(store, "Suppliers", "Lines", "SUPPLIER_KEY", "SUPPLIER_KEY");
                result = true;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            return result;
        }

        /// <summary>
        /// Gán khoá nhóm, sắp xếp (nhà cung cấp → thuốc trước vật tư → tên) và đánh STT trong từng nhóm
        /// </summary>
        private List<Mps000529LineADO> PrepareLines()
        {
            List<Mps000529LineADO> lines = rdo.Lines != null ? rdo.Lines.Where(o => o != null).ToList() : new List<Mps000529LineADO>();
            foreach (Mps000529LineADO line in lines)
            {
                line.SUPPLIER_KEY = line.SUPPLIER_ID ?? 0;
                if (!line.SUPPLIER_ID.HasValue)
                {
                    line.SUPPLIER_NAME = NO_SUPPLIER_NAME;
                }
            }
            lines = lines
                .OrderBy(o => o.SUPPLIER_KEY == 0 ? 1 : 0)
                .ThenBy(o => o.SUPPLIER_NAME)
                .ThenBy(o => o.IS_MATERIAL ? 1 : 0)
                .ThenBy(o => o.TYPE_NAME)
                .ToList();
            foreach (IGrouping<long, Mps000529LineADO> g in lines.GroupBy(o => o.SUPPLIER_KEY))
            {
                int stt = 1;
                foreach (Mps000529LineADO line in g)
                {
                    line.STT = stt++;
                }
            }
            return lines;
        }

        private List<Mps000529SupplierADO> BuildSuppliers(List<Mps000529LineADO> lines)
        {
            List<Mps000529SupplierADO> result = new List<Mps000529SupplierADO>();
            int stt = 1;
            foreach (IGrouping<long, Mps000529LineADO> g in lines.GroupBy(o => o.SUPPLIER_KEY))
            {
                Mps000529LineADO first = g.First();
                Mps000529SupplierADO s = new Mps000529SupplierADO();
                s.SUPPLIER_KEY = g.Key;
                s.STT = stt++;
                s.SUPPLIER_CODE = first.SUPPLIER_CODE;
                s.SUPPLIER_NAME = first.SUPPLIER_NAME;
                s.LINE_COUNT = g.Count();
                s.SUM_TOTAL_PRICE = g.Sum(o => o.TOTAL_PRICE);
                s.SUM_VAT_PRICE = g.Sum(o => o.VAT_PRICE);
                s.SUM_TOTAL_PRICE_WITH_VAT = g.Sum(o => o.TOTAL_PRICE_WITH_VAT);
                result.Add(s);
            }
            return result;
        }

        private void SetSingleKeyPlus(List<Mps000529LineADO> lines)
        {
            try
            {
                V_HIS_ANTICIPATE a = rdo.Anticipate;
                if (a != null)
                {
                    SetSingleKey(new KeyValue(Mps000529ExtendSingleKey.SUPPLY_PERIOD_STR, PeriodToString(a.SUPPLY_PERIOD)));
                    SetSingleKey(new KeyValue(Mps000529ExtendSingleKey.SUBMIT_TIME_STR, TimeToString(a.SUBMIT_TIME)));
                    SetSingleKey(new KeyValue(Mps000529ExtendSingleKey.PHARMACY_CONFIRM_TIME_STR, TimeToString(a.PHARMACY_CONFIRM_TIME)));
                    SetSingleKey(new KeyValue(Mps000529ExtendSingleKey.SUPPLY_APPROVE_TIME_STR, TimeToString(a.SUPPLY_APPROVE_TIME)));
                    SetSingleKey(new KeyValue(Mps000529ExtendSingleKey.SUPPLY_APPROVE_DATE_SEPARATE_STR, DateSeparateString(a.SUPPLY_APPROVE_TIME)));
                }

                decimal sumPrice = lines.Sum(o => o.TOTAL_PRICE);
                decimal sumVat = lines.Sum(o => o.VAT_PRICE);
                decimal sumAll = lines.Sum(o => o.TOTAL_PRICE_WITH_VAT);
                SetSingleKey(new KeyValue(Mps000529ExtendSingleKey.SUM_TOTAL_PRICE, sumPrice));
                SetSingleKey(new KeyValue(Mps000529ExtendSingleKey.SUM_VAT_PRICE, sumVat));
                SetSingleKey(new KeyValue(Mps000529ExtendSingleKey.SUM_TOTAL_PRICE_WITH_VAT, sumAll));
                SetSingleKey(new KeyValue(Mps000529ExtendSingleKey.SUM_TOTAL_PRICE_WITH_VAT_TEXT, MoneyToText(sumAll)));
                SetSingleKey(new KeyValue(Mps000529ExtendSingleKey.LINE_COUNT, lines.Count));
                SetSingleKey(new KeyValue(Mps000529ExtendSingleKey.SUPPLIER_COUNT, lines.Select(o => o.SUPPLIER_KEY).Distinct().Count()));

                AddObjectKeyIntoListkey<V_HIS_ANTICIPATE>(a);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        internal static string MoneyToText(decimal money)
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
        /// yyyyMM01000000 -> MM/yyyy
        /// </summary>
        internal static string PeriodToString(long? period)
        {
            if (!period.HasValue || period.Value < 10000000000000)
            {
                return "";
            }
            string s = period.Value.ToString();
            return s.Substring(4, 2) + "/" + s.Substring(0, 4);
        }

        internal static string TimeToString(long? time)
        {
            return time.HasValue ? Inventec.Common.DateTime.Convert.TimeNumberToTimeString(time.Value) : "";
        }

        /// <summary>
        /// "Ngày dd tháng MM năm yyyy"
        /// </summary>
        internal static string DateSeparateString(long? time)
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
                if (rdo != null && rdo.Anticipate != null)
                {
                    log = "ANTICIPATE_CODE: " + rdo.Anticipate.ANTICIPATE_CODE;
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
