/* IVT
 * @Project : hisnguonmo
 * Copyright (C) 2017 INVENTEC
 *  
 * This program is free software: you can redistribute it and/or modify
 * it under the terms of the GNU General Public License as published by
 * the Free Software Foundation, either version 3 of the License, or
 * (at your option) any later version.
 *  
 * This program is distributed in the hope that it will be useful,
 * but WITHOUT ANY WARRANTY; without even the implied warranty of
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
 * GNU General Public License for more details.
 *  
 * You should have received a copy of the GNU General Public License
 * along with this program. If not, see <http://www.gnu.org/licenses/>.
 */
using DevExpress.XtraEditors;
using HIS.Desktop.ApiConsumer;
using Inventec.Common.BankQrCode;
using Inventec.Common.BankQrCode.ADO;
using Inventec.Common.Logging;
using Inventec.Common.QRCoder;
using Inventec.Core;
using MOS.EFMODEL.DataModels;
using MOS.TDO;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace HIS.Desktop.Common.BankQrCode
{
    public class QrCodeProcessor
    {
        public static Dictionary<string, string> DicContentBank = new Dictionary<string, string>();

        private static readonly object errorLock = new object();
        private static string lastErrorMessage;

        /// <summary>
        /// (vCong 62522) Lỗi (đã phân loại nguồn) của lần CreateQrImage gần nhất mà chưa được hiện cho người dùng:
        /// cấu hình QR sai định dạng, máy chủ không trả mã QR... Null nếu không có lỗi.
        /// Trước đây các lỗi này chỉ ghi log Debug nên người dùng chỉ thấy ô QR trống.
        /// </summary>
        public static string LastErrorMessage
        {
            get { lock (errorLock) { return lastErrorMessage; } }
        }

        private static void SetError(string message)
        {
            lock (errorLock)
            {
                if (lastErrorMessage == null && !String.IsNullOrWhiteSpace(message)) lastErrorMessage = message;
            }
        }

        private static string BankNameOfKey(string key)
        {
            if (String.IsNullOrWhiteSpace(key)) return "tạo mã QR";
            string[] banks = { "BIDV", "PVCB", "MBB", "VCB", "CTG", "NAPAS", "SHB", "VPB", "DLTW", "TCB", "Vietinbank", "LPBank", "AGR" };
            foreach (string b in banks)
            {
                if (key.IndexOf("." + b + "Info", StringComparison.OrdinalIgnoreCase) > -1) return b;
            }
            return key;
        }

        /// <summary>
        /// Cau hinh BIDVInfo bat thu ho qua tai khoan dinh danh (DppQrOption = 1): QR do MOS sinh (VietQR TK dinh danh).
        /// Khong co truong hoac khac 1 -> false (giu luong cu). Cau hinh sai dinh dang JSON -> false.
        /// </summary>
        private static bool IsBidvDppQr(string configValue)
        {
            try
            {
                if (String.IsNullOrWhiteSpace(configValue) || configValue.IndexOf("DppQrOption", StringComparison.OrdinalIgnoreCase) < 0) return false;
                JObject jsonObject = JObject.Parse(configValue);
                JToken option = jsonObject.GetValue("DppQrOption", StringComparison.OrdinalIgnoreCase);
                return option != null && option.Type != JTokenType.Null && option.ToString().Trim() == "1";
            }
            catch (Exception ex)
            {
                LogSystem.Warn(ex);
                return false;
            }
        }

        public static Dictionary<string, object> CreateQrImage(HIS_TRANS_REQ data, List<HIS_CONFIG> configValue)
        {
            Dictionary<string, object> result = null;
            lock (errorLock) { lastErrorMessage = null; }
            if (data != null)
            {
                bool IsQrDynamic = false;
                bool IsGenQrBidvApi = false;
                MOS.TDO.QrPaymentGenerateResultTDO QrBidv = null;
                #region "BIDV"
                if (configValue != null && configValue.Count > 0 && configValue.Exists(p => p.KEY.Replace(" ", "").IndexOf(string.Format(".{0}Info", "BIDV")) > -1))
                {
                    var configBIDV = configValue.FirstOrDefault(p => p.KEY.Replace(" ", "").IndexOf(string.Format(".{0}Info", "BIDV")) > -1);
                    if (configBIDV != null && !string.IsNullOrEmpty(configBIDV.VALUE) && IsBidvDppQr(configBIDV.VALUE))
                    {
                        //BIDV thu ho qua tai khoan dinh danh (DppQrOption = 1): MOS sinh VietQR chuyen khoan vao TK dinh danh
                        //(DppPrefix + TRANS_REQ_CODE), BIDV goi van tin/bao co ve MOS bidv/dpp/*. Client chi hien thi QR_TEXT MOS tra ve.
                        //Khong bat option thi giu nguyen luong cu ben duoi (OPEN_API hoac client tu sinh QR merchant).
                        CommonParam param = new CommonParam();
                        MOS.TDO.QrPaymentGenerateTDO tdo = new MOS.TDO.QrPaymentGenerateTDO();
                        tdo.TransReqId = data.ID;
                        tdo.Bank = "BIDV";
                        tdo.BankConfig = configBIDV.VALUE;
                        data = new Inventec.Common.Adapter.BackendAdapter(param).Post<HIS_TRANS_REQ>("api/HisTransReq/QrPaymentGenerate", ApiConsumers.MosConsumer, tdo, param);
                        if (data == null && param.Messages.Count > 0)
                        {
                            XtraMessageBox.Show(param.GetMessage());
                            return null;
                        }
                        else if (data == null)
                        {
                            LogSystem.Info(LogUtil.TraceData("data: ", data));
                            SetError(Inventec.Common.IntegrationError.IntegrationErrorMessage.NoResponse(Inventec.Common.IntegrationError.IntegrationPartner.Bank("BIDV"), "tạo mã QR tài khoản định danh (qua máy chủ HIS)"));
                            return null;
                        }

                        if (string.IsNullOrEmpty(data.QR_TEXT))
                        {
                            //Khong duoc roi ve QR merchant: tien se khong vao TK dinh danh
                            LogSystem.Warn("BIDV DppQrOption = 1 nhung MOS khong tra QR_TEXT. TransReqId=" + data.ID);
                            SetError("Máy chủ HIS không trả về mã QR tài khoản định danh BIDV. Vui lòng kiểm tra cấu hình BIDVInfo (DppPrefix) và log máy chủ MOS.");
                            return null;
                        }
                        configValue = new List<HIS_CONFIG>();
                        configValue.Add(new HIS_CONFIG() { KEY = "DYNAMIC", VALUE = data.QR_TEXT });
                        IsQrDynamic = true;
                    }
                    else if (configBIDV != null && !string.IsNullOrEmpty(configBIDV.VALUE) && configBIDV.VALUE.IndexOf("GenQrMethod") > -1)
                    {
                        JObject jsonObject = JObject.Parse(configBIDV.VALUE);
                        string genQrMethod = jsonObject["GenQrMethod"].ToString();
                        if (genQrMethod == "OPEN_API")
                        {
                            CommonParam param = new CommonParam();
                            MOS.TDO.QrPaymentGenerateTDO tdo = new MOS.TDO.QrPaymentGenerateTDO();
                            tdo.TransReqId = data.ID;
                            tdo.Bank = "BIDV";
                            tdo.BankConfig = configBIDV.VALUE;
                            QrBidv = new Inventec.Common.Adapter.BackendAdapter(param).Post<QrPaymentGenerateResultTDO>("api/HisTransReq/QrPaymentGenerateImg", ApiConsumers.MosConsumer, tdo, param);
                            if (QrBidv == null && param.Messages.Count > 0)
                            {
                                XtraMessageBox.Show(param.GetMessage());
                                return null;
                            }
                            else if (QrBidv == null)
                            {
                                LogSystem.Info(LogUtil.TraceData("data: ", QrBidv));
                                SetError(Inventec.Common.IntegrationError.IntegrationErrorMessage.NoResponse(Inventec.Common.IntegrationError.IntegrationPartner.Bank("BIDV"), "tạo mã QR (qua máy chủ HIS)")); // vCong 62522 
                                return null;
                            }
                            else
                            {
                                IsGenQrBidvApi = true;
                            }
                        }
                    }
                }
                else if (configValue != null && configValue.Count > 0 && configValue.Exists(p => p.KEY.Replace(" ", "").IndexOf(string.Format(".{0}Info", "PVCB")) > -1))
                {
                    var configPVCB = configValue.FirstOrDefault(p => p.KEY.Replace(" ", "").IndexOf(string.Format(".{0}Info", "PVCB")) > -1);
                    if (configPVCB != null && !string.IsNullOrEmpty(configPVCB.VALUE) && configPVCB.VALUE.IndexOf("GenQrMethod") > -1)
                    {
                        JObject jsonObject = JObject.Parse(configPVCB.VALUE);
                        string genQrMethod = jsonObject["GenQrMethod"].ToString();
                        if (genQrMethod == "OPEN_API")
                        {
                            CommonParam param = new CommonParam();
                            MOS.TDO.QrPaymentGenerateTDO tdo = new MOS.TDO.QrPaymentGenerateTDO();
                            tdo.TransReqId = data.ID;
                            tdo.Bank = "PVCB";
                            tdo.BankConfig = configPVCB.VALUE;
                            data = new Inventec.Common.Adapter.BackendAdapter(param).Post<HIS_TRANS_REQ>("api/HisTransReq/QrPaymentGenerate", ApiConsumers.MosConsumer, tdo, param);
                            if (data == null && param.Messages.Count > 0)
                            {
                                XtraMessageBox.Show(param.GetMessage());
                                return null;
                            }
                            else if (data == null)
                            {
                                LogSystem.Info(LogUtil.TraceData("data: ", data));
                                SetError(Inventec.Common.IntegrationError.IntegrationErrorMessage.NoResponse(Inventec.Common.IntegrationError.IntegrationPartner.Bank("PVcomBank"), "tạo mã QR (qua máy chủ HIS)")); // vCong 62522
                                return null;
                            }
                        }

                        if (data != null && !string.IsNullOrEmpty(data.QR_TEXT))
                        {
                            configValue = new List<HIS_CONFIG>();
                            configValue.Add(new HIS_CONFIG() { KEY = "DYNAMIC", VALUE = data.QR_TEXT });
                            IsQrDynamic = true;
                        }
                    }
                }
                #endregion
                #region "MBB", "VCB", "CTG", "NAPAS", "SHB", "DLTW", "TCB"
                else
                {
                    List<string> banks = new List<string>() { "MBB", "VCB", "CTG", "NAPAS", "SHB", "VPB", "DLTW", "TCB" };
                    if (string.IsNullOrEmpty(data.QR_TEXT) && configValue != null && configValue.Count > 0 && banks.Exists(o => configValue.Exists(p => p.KEY.Replace(" ", "").IndexOf(string.Format(".{0}Info", o)) > -1)))
                    {
                        if (configValue.Count == 1)
                        {
                            CommonParam param = new CommonParam();
                            MOS.TDO.QrPaymentGenerateTDO tdo = new MOS.TDO.QrPaymentGenerateTDO();
                            tdo.TransReqId = data.ID;

                            if (configValue[0].KEY.Contains("MBB")) tdo.Bank = "MBB";
                            else if (configValue[0].KEY.Contains("VCB")) tdo.Bank = "VCB";
                            else if (configValue[0].KEY.Contains("CTG")) tdo.Bank = "CTG";
                            else if (configValue[0].KEY.Contains("NAPAS")) tdo.Bank = "NAPAS";
                            else if (configValue[0].KEY.Contains("SHB")) tdo.Bank = "SHB";
                            else if (configValue[0].KEY.Contains("VPB")) tdo.Bank = "VPB";
                            else if (configValue[0].KEY.Contains("DLTW")) tdo.Bank = "DLTW";
                            else if (configValue[0].KEY.Contains("TCB")) tdo.Bank = "TCB";
                            else tdo.Bank = "UNKNOWN";

                            tdo.BankConfig = configValue[0].VALUE;

                            data = new Inventec.Common.Adapter.BackendAdapter(param).Post<HIS_TRANS_REQ>(
                                "api/HisTransReq/QrPaymentGenerate",
                                ApiConsumers.MosConsumer,
                                tdo,
                                param
                            );

                            if (data == null && param.Messages.Count > 0)
                            {
                                XtraMessageBox.Show(param.GetMessage());
                                return null;
                            }
                            else if (data == null)
                            {
                                LogSystem.Info(LogUtil.TraceData("data: ", data));
                                SetError(Inventec.Common.IntegrationError.IntegrationErrorMessage.NoResponse(Inventec.Common.IntegrationError.IntegrationPartner.Bank(tdo.Bank), "tạo mã QR (qua máy chủ HIS)")); // vCong 62522
                                return null;
                            }
                        }

                        else
                        {
                            configValue = configValue.Where(o => !banks.Exists(p => o.KEY.IndexOf(p) > -1)).ToList();
                        }
                    }

                    if (data != null && !string.IsNullOrEmpty(data.QR_TEXT))
                    {
                        configValue = new List<HIS_CONFIG>();
                        configValue.Add(new HIS_CONFIG() { KEY = "DYNAMIC", VALUE = data.QR_TEXT });
                        IsQrDynamic = true;
                    }
                }

                
                #endregion

                if (configValue != null && configValue.Count > 0)
                {
                    result = new Dictionary<string, object>();
                    List<Task> taskall = new List<Task>();
                    foreach (var config in configValue)
                    {
                        Task tsQr = Task.Factory.StartNew((object obj) =>
                        {
                            HIS_CONFIG cfg = obj as HIS_CONFIG;

                            string value = !String.IsNullOrWhiteSpace(cfg.VALUE) ? cfg.VALUE : cfg.DEFAULT_VALUE;
                            if (!String.IsNullOrWhiteSpace(value))
                            {
                                ProvinceType bankType = ProvinceType.BIDV;
                                string key = GetTemplateKey(cfg.KEY, ref bankType);

                                // GetTemplateKey returns null for a bank that has no template key mapping.
                                // Writing result[null] throws and Task.WaitAll then aborts every other bank,
                                // so the whole print loses its QR image and payment amount.
                                // Skip the unsupported config instead and let the supported ones through.
                                if (String.IsNullOrWhiteSpace(key))
                                {
                                    Inventec.Common.Logging.LogSystem.Warn(
                                        "QrCodeProcessor.CreateQrImage: bo qua cau hinh ngan hang khong duoc ho tro. KEY=" + cfg.KEY);
                                    return;
                                }

                                BankQrCodeInputADO inputData = new BankQrCodeInputADO();
                                inputData.Amount = data.AMOUNT;
                                inputData.TransactionCode = data.TRANS_REQ_CODE;
                                inputData.SystemConfig = value;
                                inputData.Purpose = data.TDL_TREATMENT_CODE;
                                BankQrCodeProcessor bankQrCode = new BankQrCodeProcessor(inputData);
                                if (IsGenQrBidvApi && QrBidv != null && QrBidv.TransReqId == data.ID)
                                {
                                    result[key] = Convert.FromBase64String(ConvertString(QrBidv.ImgQrBase64));
                                    using (var ms = new MemoryStream((byte[])result[key]))
                                    {
                                        QRCodeResult[] QRCodeResultArray = (new QRDecoder()).ImageDecoder(new Bitmap(ms));
                                        DicContentBank[data.TRANS_REQ_CODE] = QRCodeResult.ConvertResultToDisplayString(QRCodeResultArray);
                                    }
                                }
                                else
                                {
                                    ResultQrCode qrData = IsQrDynamic ? new ResultQrCode() { Data = config.VALUE } : bankQrCode.GetQrCode(bankType);
                                    DicContentBank[data.TRANS_REQ_CODE] = qrData.Data;
                                    if (!String.IsNullOrWhiteSpace(qrData.Data))
                                    {
                                        QRCodeGenerator qrGenerator = new QRCodeGenerator();
                                        QRCodeData qrCodeData = qrGenerator.CreateQrCode(qrData.Data, QRCodeGenerator.ECCLevel.Q);
                                        BitmapByteQRCode qrCode = new BitmapByteQRCode(qrCodeData);
                                        byte[] qrCodeImage = qrCode.GetGraphic(20);
                                        result[key] = qrCodeImage;
                                    }
                                    else
                                    {
                                        Inventec.Common.Logging.LogSystem.Debug(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => inputData), inputData));
                                        Inventec.Common.Logging.LogSystem.Debug(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => qrData), qrData));
                                        // (vCong 62522) giữ lý do để màn hình hiện cho người dùng thay vì ô QR trống
                                        SetError(!String.IsNullOrWhiteSpace(qrData.Message)
                                            ? (Inventec.Common.IntegrationError.IntegrationErrorMessage.IsBuilt(qrData.Message)
                                                ? qrData.Message
                                                : Inventec.Common.IntegrationError.IntegrationErrorMessage.ConfigError(Inventec.Common.IntegrationError.IntegrationPartner.Bank(BankNameOfKey(cfg.KEY)), "Không tạo được mã QR: " + qrData.Message))
                                            : Inventec.Common.IntegrationError.IntegrationErrorMessage.ConfigError(Inventec.Common.IntegrationError.IntegrationPartner.Bank(BankNameOfKey(cfg.KEY)),
                                                "Không tạo được mã QR từ cấu hình " + cfg.KEY + ": kiểm tra lại thông tin merchant trong cấu hình hệ thống"));
                                    }
                                }
                            }
                        }, config);
                        taskall.Add(tsQr);
                    }

                    Task.WaitAll(taskall.ToArray());
                }

                if (data != null && !String.IsNullOrWhiteSpace(data.TRANS_REQ_CODE))
                {
                    result["TRANS_REQ_CODE"] = data.TRANS_REQ_CODE;
                    result["PAYMENT_QR_AMOUNT"] = data.AMOUNT;
                }
            }
            return result;
        }

        private static string ConvertString(string imgBase64)
        {
            try
            {
                int n = imgBase64.Length % 4;
                if (n > 0)
                {
                    for (int i = 0; i < (4 - n); i++)
                    {
                        imgBase64 += "=";
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            return imgBase64;
        }
        private static string GetTemplateKey(string key, ref ProvinceType bankType)
        {
            string result = null;
            switch (key)
            {
                case "HIS.Desktop.Plugins.PaymentQrCode.VietinbankInfo":
                    result = "PAYMENT_QR_CODE_VIETINBANK";
                    bankType = ProvinceType.VIETINBANK;
                    break;
                case "HIS.Desktop.Plugins.PaymentQrCode.BIDVInfo":
                    result = "PAYMENT_QR_CODE_BIDV";
                    bankType = ProvinceType.BIDV;
                    break;
                case "HIS.Desktop.Plugins.PaymentQrCode.LPBankInfo":
                    result = "PAYMENT_QR_CODE_LPBANK";
                    bankType = ProvinceType.LPBANK;
                    break;
                case "HIS.Desktop.Plugins.PaymentQrCode.PVCBInfo":
                    result = "PAYMENT_QR_CODE_PVCB";
                    bankType = ProvinceType.PVCB;
                    break;
                case "HIS.Desktop.Plugins.PaymentQrCode.AGRInfo":
                    result = "PAYMENT_QR_CODE_AGR";
                    bankType = ProvinceType.LPBANK;
                    break;
                case "DYNAMIC":
                    result = "PAYMENT_QR_CODE_DYNAMIC";
                    bankType = ProvinceType.DYNAMIC;
                    break;
                default:
                    break;
            }

            return result;
        }
    }
}
