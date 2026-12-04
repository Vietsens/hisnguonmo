using HIS.Desktop.ApiConsumer;
using HIS.Desktop.LocalStorage.BackendData;
using HIS.Desktop.LocalStorage.ConfigSystem;
using HIS.Desktop.LocalStorage.LocalData;
using HIS.Desktop.LocalStorage.Location;
using HIS.Desktop.Plugins.SupplyAnticipateCreate.ADO;
using HIS.Desktop.Plugins.SupplyAnticipateCreate.Base;
using HIS.Desktop.Plugins.SupplyAnticipateCreate.Resources;
using Inventec.Desktop.Common.LanguageManager;
using Inventec.Desktop.Common.Message;
using MOS.EFMODEL.DataModels;
using MPS.Processor.Mps000529.PDO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace HIS.Desktop.Plugins.SupplyAnticipateCreate
{
    /// <summary>
    /// Việc 39336 (B2): In Phiếu dự trù cung ứng (Mps000529) — chỉ phiếu đã duyệt, nhóm theo nhà cung cấp, tiền theo SL duyệt
    /// </summary>
    public partial class frmSupplyAnticipateCreate
    {
        private void btnPrint_Click(object sender, EventArgs e)
        {
            try
            {
                if (!this.btnPrint.Visible || this.anticipate == null || this.CurrentStt() != SupplyConstant.STT__APPROVED)
                {
                    return;
                }
                Inventec.Common.RichEditor.RichEditorStore richEditor = new Inventec.Common.RichEditor.RichEditorStore(
                    ApiConsumers.SarConsumer, ConfigSystems.URI_API_SAR, LanguageManager.GetLanguage(), PrintStoreLocation.ROOT_PATH);
                richEditor.RunPrintTemplate(Mps000529PDO.printTypeCode, this.DelegateRunPrinter);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private bool DelegateRunPrinter(string printTypeCode, string fileName)
        {
            bool result = false;
            try
            {
                Mps000529PDO pdo = new Mps000529PDO(this.anticipate, this.BuildPrintLines());
                string printerName = GlobalVariables.dicPrinter != null && GlobalVariables.dicPrinter.ContainsKey(printTypeCode) ? GlobalVariables.dicPrinter[printTypeCode] : "";
                MPS.ProcessorBase.Core.PrintData printData = new MPS.ProcessorBase.Core.PrintData(printTypeCode, fileName, pdo, MPS.ProcessorBase.PrintConfig.PreviewType.ShowDialog, printerName);
                result = MPS.MpsPrinter.Run(printData);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            return result;
        }

        private List<Mps000529LineADO> BuildPrintLines()
        {
            List<Mps000529LineADO> result = new List<Mps000529LineADO>();
            Dictionary<long, HIS_SUPPLIER> dicSupplier = new Dictionary<long, HIS_SUPPLIER>();
            foreach (HIS_SUPPLIER s in (this.suppliers ?? new List<HIS_SUPPLIER>()).Concat(BackendDataWorker.Get<HIS_SUPPLIER>() ?? new List<HIS_SUPPLIER>()))
            {
                if (s != null && !dicSupplier.ContainsKey(s.ID))
                {
                    dicSupplier[s.ID] = s;
                }
            }
            foreach (SupplyLineADO line in this.lines)
            {
                Mps000529LineADO ado = new Mps000529LineADO();
                ado.SUPPLIER_ID = line.SUPPLIER_ID;
                HIS_SUPPLIER supplier;
                if (line.SUPPLIER_ID.HasValue && dicSupplier.TryGetValue(line.SUPPLIER_ID.Value, out supplier))
                {
                    ado.SUPPLIER_CODE = supplier.SUPPLIER_CODE;
                    ado.SUPPLIER_NAME = supplier.SUPPLIER_NAME;
                }
                ado.IS_MATERIAL = line.IS_MATERIAL;
                ado.KIND_NAME = line.KIND_NAME;
                ado.TYPE_CODE = line.TYPE_CODE;
                ado.TYPE_NAME = line.TYPE_NAME;
                ado.SERVICE_UNIT_NAME = line.SERVICE_UNIT_NAME;
                ado.PACKING = line.PACKING;
                ado.AMOUNT = line.AMOUNT;
                ado.APPROVAL_AMOUNT = line.APPROVAL_AMOUNT;
                ado.IMP_PRICE = line.IMP_PRICE;
                ado.IMP_VAT_RATIO = line.IMP_VAT_RATIO;
                ado.NOTE = line.NOTE;
                result.Add(ado);
            }
            return result;
        }
    }
}
