using HIS.Desktop.ApiConsumer;
using HIS.Desktop.LocalStorage.ConfigSystem;
using HIS.Desktop.LocalStorage.LocalData;
using HIS.Desktop.LocalStorage.Location;
using HIS.Desktop.Plugins.SupplyOrderList.ADO;
using HIS.Desktop.Plugins.SupplyOrderList.Resources;
using Inventec.Desktop.Common.LanguageManager;
using MOS.EFMODEL.DataModels;
using MPS.Processor.Mps000528.PDO;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HIS.Desktop.Plugins.SupplyOrderList
{
    /// <summary>
    /// Việc 39336 (B3): In Đơn đặt hàng (Mps000528) và sinh tệp PDF đính kèm thư gửi nhà cung cấp
    /// </summary>
    public partial class UCSupplyOrderList
    {
        internal static string GetAttachmentName(string supplyOrderCode)
        {
            return "DonDatHang_" + (supplyOrderCode ?? "") + ".pdf";
        }

        private void btnPrint_Click(object sender, EventArgs e)
        {
            try
            {
                SupplyOrderADO row = this.GetFocusedRow();
                if (row == null || !this.btnPrint.Enabled)
                {
                    return;
                }
                List<OrderDetailADO> details = this.GetDetails(row.ID);
                Inventec.Common.RichEditor.RichEditorStore richEditor = this.CreateRichEditor();
                richEditor.RunPrintTemplate(Mps000528PDO.printTypeCode, (printTypeCode, fileName) =>
                {
                    bool result = false;
                    try
                    {
                        Mps000528PDO pdo = this.BuildOrderPdo(row, details);
                        string printerName = GlobalVariables.dicPrinter != null && GlobalVariables.dicPrinter.ContainsKey(printTypeCode) ? GlobalVariables.dicPrinter[printTypeCode] : "";
                        result = MPS.MpsPrinter.Run(new MPS.ProcessorBase.Core.PrintData(printTypeCode, fileName, pdo, MPS.ProcessorBase.PrintConfig.PreviewType.ShowDialog, printerName));
                    }
                    catch (Exception ex)
                    {
                        Inventec.Common.Logging.LogSystem.Error(ex);
                    }
                    return result;
                });
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        /// <summary>
        /// Sinh Đơn đặt hàng từ mẫu in Mps000528 rồi chuyển PDF. Trả null khi không sinh được (chưa khai báo mẫu, lỗi chuyển đổi)
        /// </summary>
        private string BuildOrderAttachmentBase64(SupplyOrderADO row, List<OrderDetailADO> details)
        {
            string base64 = null;
            try
            {
                Inventec.Common.RichEditor.RichEditorStore richEditor = this.CreateRichEditor();
                richEditor.RunPrintTemplate(Mps000528PDO.printTypeCode, (printTypeCode, fileName) =>
                {
                    try
                    {
                        Mps000528PDO pdo = this.BuildOrderPdo(row, details);
                        MemoryStream excelStream = new MemoryStream();
                        MPS.ProcessorBase.Core.PrintData printData = new MPS.ProcessorBase.Core.PrintData(printTypeCode, fileName, pdo, MPS.ProcessorBase.PrintConfig.PreviewType.SaveFile, "", 1, excelStream);
                        if (!MPS.MpsPrinter.Run(printData) || printData.saveMemoryStream == null || printData.saveMemoryStream.Length == 0)
                        {
                            Inventec.Common.Logging.LogSystem.Warn("39336 dinh kem don dat hang: Mps000528 khong sinh duoc file, don " + row.SUPPLY_ORDER_CODE);
                            return false;
                        }
                        printData.saveMemoryStream.Position = 0;
                        using (MemoryStream pdfStream = new MemoryStream())
                        {
                            if (!Inventec.Common.FileConvert.Convert.ExcelToPdfUsingFlex(printData.saveMemoryStream, "", pdfStream, "") || pdfStream.Length == 0)
                            {
                                Inventec.Common.Logging.LogSystem.Warn("39336 dinh kem don dat hang: chuyen PDF that bai, don " + row.SUPPLY_ORDER_CODE);
                                return false;
                            }
                            base64 = System.Convert.ToBase64String(pdfStream.ToArray());
                        }
                        return true;
                    }
                    catch (Exception ex)
                    {
                        Inventec.Common.Logging.LogSystem.Error(ex);
                    }
                    return false;
                });
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
                base64 = null;
            }
            return base64;
        }

        private Inventec.Common.RichEditor.RichEditorStore CreateRichEditor()
        {
            return new Inventec.Common.RichEditor.RichEditorStore(ApiConsumers.SarConsumer, ConfigSystems.URI_API_SAR, LanguageManager.GetLanguage(), PrintStoreLocation.ROOT_PATH);
        }

        private List<OrderDetailADO> GetDetails(long orderId)
        {
            List<OrderDetailADO> details;
            if (!this.dicDetail.TryGetValue(orderId, out details) || details == null)
            {
                details = new List<OrderDetailADO>();
            }
            return details;
        }

        private Mps000528PDO BuildOrderPdo(SupplyOrderADO row, List<OrderDetailADO> details)
        {
            V_HIS_SUPPLY_ORDER order = new V_HIS_SUPPLY_ORDER();
            Inventec.Common.Mapper.DataObjectMapper.Map<V_HIS_SUPPLY_ORDER>(order, row);
            List<Mps000528DetailADO> lines = new List<Mps000528DetailADO>();
            foreach (OrderDetailADO d in details)
            {
                Mps000528DetailADO ado = new Mps000528DetailADO();
                ado.IS_MATERIAL = d.IS_MATERIAL;
                ado.KIND_NAME = ResourceLanguageManager.Get(d.IS_MATERIAL ? "Kind.Material" : "Kind.Medicine");
                ado.TYPE_CODE = d.TYPE_CODE;
                ado.TYPE_NAME = d.TYPE_NAME;
                ado.SERVICE_UNIT_NAME = d.SERVICE_UNIT_NAME;
                ado.CONCENTRA = d.CONCENTRA;
                ado.PACKING_TYPE_NAME = d.PACKING_TYPE_NAME;
                ado.AMOUNT = d.AMOUNT;
                ado.IMP_UNIT_NAME = d.IMP_UNIT_NAME;
                ado.IMP_UNIT_AMOUNT = d.IMP_UNIT_AMOUNT;
                ado.IMP_PRICE = d.IMP_PRICE;
                ado.IMP_VAT_RATIO = d.IMP_VAT_RATIO;
                lines.Add(ado);
            }
            return new Mps000528PDO(order, lines);
        }
    }
}
