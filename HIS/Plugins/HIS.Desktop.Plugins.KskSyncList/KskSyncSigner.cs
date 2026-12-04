/* IVT
 * @Project : hisnguonmo
 * Copyright (C) 2026 INVENTEC
 *
 * This program is free software: you can redistribute it and/or modify
 * it under the terms of the GNU General Public License as published by
 * the Free Software Foundation, either version 3 of the License, or
 * (at your option) any later version.
 */
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using EMR.WCF.DCO;
using HIS.Desktop.ADO;
using HIS.Desktop.ApiConsumer;
using HIS.Desktop.Controls.Session;
using HIS.Desktop.Plugins.KskSyncList.ADO;
using Inventec.Common.Adapter;
using Inventec.Common.SignLibrary.ServiceSign;
using Inventec.Core;
using Newtonsoft.Json;

namespace HIS.Desktop.Plugins.KskSyncList
{
    /// <summary>
    /// Ký số DỮ LIỆU cho gói QĐ 1551 vào thẻ CKS_BENH_VIEN — xử lý y hệt HIS.Desktop.Plugins.ExportXmlQD130
    /// (SettingSignADO): HSM ký qua api/EmrSign/SignXmlBhyt; USB token ký qua WCF SignProcessorClient.SignXml130.
    /// Khác ExportXmlQD130 ở chỗ tag chữ ký là CKS_BENH_VIEN (thay vì CHUKYDONVI).
    /// Nhận chuỗi XML gốc -> trả chuỗi XML đã chèn chữ ký (dùng làm dataSigner cho CreateQd1551Main).
    /// </summary>
    internal class KskSyncSigner
    {
        private const string SIGN_TAG = "CKS_BENH_VIEN";
        private readonly SettingSignADO setting;

        // Người kết luận đã ký lỗi trong lượt này (loginname -> lý do). Hồ sơ còn lại của người đó bỏ qua luôn,
        // lượt đồng bộ sau thử lại. Tránh gọi server hàng loạt khi bác sĩ chưa có phiên ký.
        private readonly System.Collections.Generic.Dictionary<string, string> concluderFailures =
            new System.Collections.Generic.Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        internal KskSyncSigner(SettingSignADO setting)
        {
            this.setting = setting;
        }

        /// <summary>Ký chuỗi XML vào thẻ CKS_BENH_VIEN. Trả null nếu ký thất bại.</summary>
        internal string SignCksBenhVien(string xml)
        {
            try
            {
                if (this.setting == null || string.IsNullOrEmpty(xml)) return xml;
                // Base64 nội dung thẻ người kết luận TRƯỚC khi ký CKS_BENH_VIEN: chữ ký viện bao trùm đúng
                // chuỗi base64 sẽ gửi đi (đổi sau khi ký viện sẽ làm lệch digest chữ ký viện).
                xml = EncodeTagContentToBase64(xml, CONCLUDER_SIGN_TAG);
                string signed = this.setting.IsHsm ? SignByHsm(xml) : SignByUsbToken(xml, SIGN_TAG);
                Inventec.Common.Logging.LogSystem.Info("CKS_BENH_VIEN: ky bang "
                    + (this.setting.IsHsm ? "HSM" : "USB token") + " -> "
                    + ((signed == null) ? "THAT BAI (null)"
                        : ("do dai chu ky trong the = " + TagValueLength(signed, SIGN_TAG) + " ky tu")));
                if (signed != null) signed = EncodeTagContentToBase64(signed, SIGN_TAG);
                return signed;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
                return null;
            }
        }

        // HSM: ký qua backend EMR (api/EmrSign/SignXmlBhyt) — như ExportXmlQD130.SourceFileSignApi
        private string SignByHsm(string xml)
        {
            try
            {
                string xmlBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(xml));
                CommonParam param = new CommonParam();
                EMR.SDO.SignXmlBhytSDO sdo = new EMR.SDO.SignXmlBhytSDO();
                sdo.XmlBase64 = xmlBase64;
                sdo.TagStoreSignatureValue = SIGN_TAG;
                sdo.ConfigData = new EMR.SDO.XmlConfigDataSDO()
                {
                    HsmSerialNumber = setting.SerialNumber,
                    HsmType = setting.Id,
                    HsmUserCode = setting.Name,
                    Password = setting.Password,
                    SecretKey = setting.SercetKey,
                    IdentityNumber = setting.CccdNumber
                };
                string signedBase64 = new BackendAdapter(param).Post<string>(
                    "api/EmrSign/SignXmlBhyt", ApiConsumers.EmrConsumer, sdo, SessionManager.ActionLostToken, param);
                SessionManager.ProcessTokenLost(param);
                if (param != null && param.Messages != null && param.Messages.Count > 0)
                    Inventec.Common.Logging.LogSystem.Warn(string.Join(Environment.NewLine, param.Messages));
                if (string.IsNullOrEmpty(signedBase64)) return null;
                return Encoding.UTF8.GetString(Convert.FromBase64String(signedBase64));
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
                return null;
            }
        }

        private const string CONCLUDER_SIGN_TAG = "CKS_NGUOI_KET_LUAN";

        /// <summary>
        /// Ký số thẻ CKS_NGUOI_KET_LUAN NGAY TRÊN chuỗi XML thật của hồ sơ (không ký file rác) bằng chứng thư
        /// HSM của NGƯỜI KẾT LUẬN — thông tin lấy từ EMR_SIGNER (tài khoản/mật khẩu/CCCD/khóa bí mật/serial),
        /// HsmType theo cấu hình ký số của viện (setting.Id). Gọi api/EmrSign/SignXmlBhyt.
        /// Dùng khi cấu hình ký số chọn HSM (chọn USB token -> SignXmlByConcluderUsb) — cần đã chọn hệ thống
        /// HSM (setting.Id > 0).
        /// Gửi kèm SignerLoginname = người kết luận: server EMR ký hộ bằng PHIÊN ĐÃ LƯU của người kết luận,
        /// không mở phiên mới (mở phiên mới làm bác sĩ mất phiên đang dùng).
        /// Trả về:
        /// - XML đã chèn chữ ký khi ký được;
        /// - nguyên XML gốc khi KHÔNG cấu hình ký (chưa chọn HSM / người kết luận không có chứng thư) — như cũ;
        /// - null khi ký THẤT BẠI (chưa có phiên, lỗi HSM, chữ ký rỗng) -> người gọi KHÔNG đẩy hồ sơ.
        /// GỌI TRƯỚC khi ký CKS_BENH_VIEN (để chữ ký viện bao trùm cả chữ ký người kết luận).
        /// </summary>
        internal string SignXmlByConcluder(string xml, EMR.EFMODEL.DataModels.EMR_SIGNER signer)
        {
            string concluderLoginname = (signer != null) ? signer.LOGINNAME : null;
            try
            {
                if (string.IsNullOrEmpty(xml) || this.setting == null)
                {
                    Inventec.Common.Logging.LogSystem.Info("CKS_NGUOI_KET_LUAN: BO QUA — xml rong hoac chua"
                        + " cau hinh ky so.");
                    return xml;
                }
                // KHONG phu thuoc checkbox USB token/HSM cua the CKS_BENH_VIEN: the CKS_NGUOI_KET_LUAN
                // LUON ky bang HSM cua nguoi ket luan (USB token khong the ky ho nguoi khac). Chi can HsmType
                // (loai HSM cua vien) — frmSetting luon luu cboSystem vao setting.Id ke ca khi chon USB token.
                if (this.setting.Id <= 0)
                {
                    Inventec.Common.Logging.LogSystem.Warn("CKS_NGUOI_KET_LUAN: BO QUA — chua chon HE THONG HSM"
                        + " trong form cau hinh ky so (HsmType=0). Mo lai form 'Ky so' va chon he thong HSM.");
                    return xml;
                }
                if (signer == null || string.IsNullOrEmpty(signer.PCA_SERIAL))
                {
                    Inventec.Common.Logging.LogSystem.Warn("CKS_NGUOI_KET_LUAN: BO QUA — nguoi ket luan "
                        + ((signer != null) ? signer.LOGINNAME : "(null)") + " khong co EMR_SIGNER.PCA_SERIAL.");
                    return xml;   // khong co chung thu HSM
                }
                string knownFailure = GetConcluderFailReason(concluderLoginname);
                if (knownFailure != null)
                {
                    Inventec.Common.Logging.LogSystem.Info("CKS_NGUOI_KET_LUAN: BO QUA — nguoi ket luan " + concluderLoginname
                        + " da ky loi trong luot nay, cho luot dong bo sau.");
                    return null;
                }
                long concluderHsmType = GetConcluderHsmType();
                CommonParam param = new CommonParam();
                KskSignXmlBhytSDO sdo = new KskSignXmlBhytSDO();
                sdo.XmlBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(xml));
                sdo.TagStoreSignatureValue = CONCLUDER_SIGN_TAG;
                sdo.SignerLoginname = concluderLoginname;     // ký hộ bằng phiên đã lưu của người kết luận
                sdo.ConfigData = new EMR.SDO.XmlConfigDataSDO()
                {
                    HsmSerialNumber = signer.PCA_SERIAL,       // serialNumber
                    HsmType = concluderHsmType,                // hệ thống HSM bác sĩ ký trên EMR (EMR.HSM.INTEGRATE_OPTION)
                    HsmUserCode = signer.HSM_USER_CODE,        // tài khoản
                    Password = signer.PASSWORD,                // mật khẩu
                    SecretKey = signer.SECRET_KEY,             // khóa bí mật
                    IdentityNumber = signer.CMND_NUMBER        // cccd
                };
                Inventec.Common.Logging.LogSystem.Info(string.Format(
                    "CKS_NGUOI_KET_LUAN: goi api/EmrSign/SignXmlBhyt ky ho bang phien cua nguoi ket luan {0}"
                    + " (HsmType nguoi ket luan={1}; HsmType cau hinh ky so vien={2}; the CKS_BENH_VIEN ky bang {3};"
                    + " xmlSha256={4}).",
                    concluderLoginname, concluderHsmType, setting.Id, setting.IsHsm ? "HSM" : "USB token",
                    ShortSha256(sdo.XmlBase64)));
                string signedBase64 = new BackendAdapter(param).Post<string>(
                    "api/EmrSign/SignXmlBhyt", ApiConsumers.EmrConsumer, sdo, SessionManager.ActionLostToken, param);
                SessionManager.ProcessTokenLost(param);
                string serverMessage = (param != null && param.Messages != null && param.Messages.Count > 0)
                    ? string.Join("; ", param.Messages) : null;
                if (serverMessage != null)
                    Inventec.Common.Logging.LogSystem.Warn("CKS_NGUOI_KET_LUAN: " + serverMessage);
                if (string.IsNullOrEmpty(signedBase64))
                {
                    MarkConcluderFailed(concluderLoginname, serverMessage ?? "Ký số thất bại");
                    return null;
                }
                string signedXml = Encoding.UTF8.GetString(Convert.FromBase64String(signedBase64));
                if (!HasSignatureValue(signedXml, CONCLUDER_SIGN_TAG))
                {
                    // Server cũ có thể trả XML có khối chữ ký nhưng SignatureValue rỗng (HSM lỗi) -> không dùng.
                    MarkConcluderFailed(concluderLoginname, "Chữ ký trả về không có giá trị ký (SignatureValue rỗng)");
                    return null;
                }
                Inventec.Common.Logging.LogSystem.Info("CKS_NGUOI_KET_LUAN: DA KY cho nguoi ket luan "
                    + concluderLoginname + "; do dai chu ky trong the = " + TagValueLength(signedXml, CONCLUDER_SIGN_TAG)
                    + " ky tu.");
                return signedXml;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
                MarkConcluderFailed(concluderLoginname, ex.Message);
                return null;
            }
        }

        private const string EMR_HSM_INTEGRATE_OPTION_KEY = "EMR.HSM.INTEGRATE_OPTION";
        private long? concluderHsmTypeCache;

        /// <summary>
        /// Hệ thống HSM để ký thẻ CKS_NGUOI_KET_LUAN = hệ thống bác sĩ đang ký văn bản trên EMR
        /// (EMR_CONFIG EMR.HSM.INTEGRATE_OPTION), KHÔNG lấy setting.Id: setting.Id là hệ thống của chứng thư
        /// viện dùng ký CKS_BENH_VIEN, có thể khác (vd viện ký VNPT, bác sĩ ký BKAV -> gửi nhầm VNPT là ký lỗi).
        /// Không đọc được cấu hình EMR thì dùng setting.Id như cũ.
        /// </summary>
        private long GetConcluderHsmType()
        {
            if (this.concluderHsmTypeCache.HasValue) return this.concluderHsmTypeCache.Value;
            long result = this.setting.Id;
            try
            {
                var emrConfig = HIS.Desktop.LocalStorage.BackendData.BackendDataWorker.Get<EMR.EFMODEL.DataModels.EMR_CONFIG>()
                    .FirstOrDefault(o => o.KEY == EMR_HSM_INTEGRATE_OPTION_KEY);
                string value = (emrConfig != null) ? (emrConfig.VALUE ?? emrConfig.DEFAULT_VALUE) : null;
                long emrHsmType;
                if (!string.IsNullOrWhiteSpace(value) && long.TryParse(value.Trim(), out emrHsmType) && emrHsmType > 0)
                {
                    result = emrHsmType;
                }
                else
                {
                    Inventec.Common.Logging.LogSystem.Warn("CKS_NGUOI_KET_LUAN: khong doc duoc EMR_CONFIG "
                        + EMR_HSM_INTEGRATE_OPTION_KEY + " (gia tri '" + value + "') -> dung HsmType cau hinh ky so vien = "
                        + this.setting.Id);
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
            this.concluderHsmTypeCache = result;
            return result;
        }

        /// <summary>Lý do người kết luận đã ký lỗi trong lượt này (null nếu chưa lỗi).</summary>
        internal string GetConcluderFailReason(string concluderLoginname)
        {
            if (string.IsNullOrEmpty(concluderLoginname)) return null;
            string reason;
            return this.concluderFailures.TryGetValue(concluderLoginname, out reason) ? reason : null;
        }

        /// <summary>Lý do mặc định khi ký thẻ người kết luận lỗi mà không có thông báo chi tiết.</summary>
        internal const string CONCLUDER_FAIL_DEFAULT_REASON = "Chưa ký được chữ ký người kết luận. Hồ sơ chưa được đẩy cổng nào."
            + " Bác sĩ kết luận cần ký một văn bản trên EMR, xác nhận trên app điện thoại rồi đồng bộ lại.";

        private void MarkConcluderFailed(string concluderLoginname, string message)
        {
            string detail = string.IsNullOrWhiteSpace(message) ? "Ký số thất bại" : message.Trim().TrimEnd('.');
            string reason = "Chưa ký được chữ ký người kết luận " + concluderLoginname + ": " + detail
                + ". Hồ sơ chưa được đẩy cổng nào, đồng bộ lại sau khi bác sĩ đã có phiên ký.";
            Inventec.Common.Logging.LogSystem.Warn("CKS_NGUOI_KET_LUAN: KY LOI -> KHONG DAY ho so. " + reason);
            if (!string.IsNullOrEmpty(concluderLoginname))
                this.concluderFailures[concluderLoginname] = reason;
        }

        /// <summary>
        /// Thẻ chữ ký có SignatureValue khác rỗng không. Chặn trường hợp HSM lỗi nhưng vẫn chèn khối
        /// Signature với SignatureValue rỗng (chữ ký không hợp lệ).
        /// </summary>
        private static bool HasSignatureValue(string xml, string tag)
        {
            try
            {
                if (string.IsNullOrEmpty(xml) || string.IsNullOrEmpty(tag)) return false;
                int open = xml.IndexOf("<" + tag + ">", StringComparison.OrdinalIgnoreCase);
                if (open < 0) return false;
                open += tag.Length + 2;
                int close = xml.IndexOf("</" + tag + ">", open, StringComparison.OrdinalIgnoreCase);
                if (close < 0) return false;
                string inner = xml.Substring(open, close - open);
                var match = System.Text.RegularExpressions.Regex.Match(inner,
                    @"<(?:\w+:)?SignatureValue[^>]*>([^<]*)</(?:\w+:)?SignatureValue>",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                return match.Success && !string.IsNullOrWhiteSpace(match.Groups[1].Value);
            }
            catch { return false; }
        }

        /// <summary>
        /// Thay nội dung thẻ chữ ký (khối &lt;Signature&gt;...&lt;/Signature&gt; do hàm ký chèn) bằng chuỗi base64
        /// (UTF-8) của chính khối đó. Cắt/ghép theo chuỗi, không nạp lại XmlDocument để khỏi đổi định dạng phần
        /// đã ký. Thẻ trống, tự đóng, hoặc nội dung không bắt đầu bằng '&lt;' (đã là base64) -&gt; giữ nguyên.
        /// </summary>
        private static string EncodeTagContentToBase64(string xml, string tag)
        {
            try
            {
                if (string.IsNullOrEmpty(xml) || string.IsNullOrEmpty(tag)) return xml;
                string openTag = "<" + tag + ">";
                string closeTag = "</" + tag + ">";
                int open = xml.IndexOf(openTag, StringComparison.Ordinal);
                if (open < 0) return xml;
                int contentStart = open + openTag.Length;
                int close = xml.IndexOf(closeTag, contentStart, StringComparison.Ordinal);
                if (close < 0) return xml;
                string inner = xml.Substring(contentStart, close - contentStart);
                if (string.IsNullOrWhiteSpace(inner) || !inner.TrimStart().StartsWith("<")) return xml;
                string base64 = Convert.ToBase64String(new UTF8Encoding(false).GetBytes(inner));
                Inventec.Common.Logging.LogSystem.Info(tag + ": base64 noi dung the chu ky (" + inner.Length
                    + " ky tu XML -> " + base64.Length + " ky tu base64).");
                return xml.Substring(0, contentStart) + base64 + xml.Substring(close);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
                return xml;
            }
        }

        /// <summary>16 ký tự đầu SHA256 của chuỗi, khớp với log server EMR để đối soát mà không ghi nội dung hồ sơ.</summary>
        private static string ShortSha256(string value)
        {
            try
            {
                if (string.IsNullOrEmpty(value)) return "";
                using (var sha = System.Security.Cryptography.SHA256.Create())
                {
                    byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
                    return BitConverter.ToString(hash).Replace("-", "").Substring(0, 16).ToLower();
                }
            }
            catch { return ""; }
        }

        /// <summary>Do dai gia tri cua 1 the XML (0 = the trong / khong thay the) — chi dung de ghi log doi soat.</summary>
        private static int TagValueLength(string xml, string tag)
        {
            try
            {
                if (string.IsNullOrEmpty(xml) || string.IsNullOrEmpty(tag)) return 0;
                int open = xml.IndexOf("<" + tag + ">", StringComparison.OrdinalIgnoreCase);
                if (open < 0) return 0;
                open += tag.Length + 2;
                int close = xml.IndexOf("</" + tag + ">", open, StringComparison.OrdinalIgnoreCase);
                if (close < 0) return 0;
                return close - open;
            }
            catch { return 0; }
        }

        /// <summary>Cấu hình ký số đang chọn USB token (không phải HSM).</summary>
        internal bool IsUsbToken
        {
            get { return this.setting != null && !this.setting.IsHsm; }
        }

        /// <summary>
        /// Ký thẻ CKS_NGUOI_KET_LUAN bằng USB token đang cắm ở máy trạm — dùng khi cấu hình ký số chọn USB token.
        /// Ký mọi hồ sơ bằng chứng thư USB đang chọn, KHÔNG đối chiếu người kết luận với người đăng nhập
        /// (viện chốt bỏ chặn để 1 người đẩy hết).
        /// Trả về:
        /// - XML đã chèn chữ ký khi ký được;
        /// - null khi ký lỗi -> người gọi KHÔNG đẩy hồ sơ (ghi lý do để báo).
        /// GỌI TRƯỚC khi ký CKS_BENH_VIEN (để chữ ký viện bao trùm cả chữ ký người kết luận).
        /// </summary>
        internal string SignXmlByConcluderUsb(string xml, string concluderLoginname)
        {
            try
            {
                if (string.IsNullOrEmpty(xml) || this.setting == null) return xml;
                if (GetConcluderFailReason(concluderLoginname) != null) return null;   // đã ký lỗi trong lượt này

                string signed = SignByUsbToken(xml, CONCLUDER_SIGN_TAG);
                if (signed == null || !HasSignatureValue(signed, CONCLUDER_SIGN_TAG))
                {
                    MarkConcluderFailed(concluderLoginname, "Ký bằng USB token thất bại (kiểm tra USB token đã cắm,"
                        + " đúng chứng thư đã chọn và EMR.SignProcessor đang chạy)");
                    return null;
                }
                Inventec.Common.Logging.LogSystem.Info("CKS_NGUOI_KET_LUAN: DA KY bang USB token cho nguoi ket luan "
                    + concluderLoginname + "; do dai chu ky trong the = " + TagValueLength(signed, CONCLUDER_SIGN_TAG)
                    + " ky tu.");
                return signed;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
                MarkConcluderFailed(concluderLoginname, ex.Message);
                return null;
            }
        }

        // USB token: ký qua WCF SignProcessorClient.SignXml130 (ký file) — như ExportXmlQD130 nhánh USB
        private string SignByUsbToken(string xml, string signTag)
        {
            string srcPath = null, outPath = null;
            try
            {
                if (!VerifyServiceSignProcessorIsRunning())
                {
                    Inventec.Common.Logging.LogSystem.Warn("EMR.SignProcessor chưa chạy — không ký USB token được.");
                    return null;
                }
                string tempFolder = Path.Combine(Directory.GetCurrentDirectory(), "Temp");
                Directory.CreateDirectory(tempFolder);
                srcPath = Path.Combine(tempFolder, "ksk_" + Guid.NewGuid().ToString("N") + ".xml");
                outPath = Path.Combine(tempFolder, "ksk_" + Guid.NewGuid().ToString("N") + "_signed.xml");
                File.WriteAllText(srcPath, xml, new UTF8Encoding(false));

                WcfSignDCO dco = new WcfSignDCO();
                dco.SerialNumber = setting.SerialNumber;
                dco.SourceFile = srcPath;
                dco.OutputFile = outPath;
                dco.PIN = "";
                dco.fieldSigned = signTag;

                SignProcessorClient client = new SignProcessorClient();
                var result = client.SignXml130(JsonConvert.SerializeObject(dco));
                if (result != null && result.Success && File.Exists(result.OutputFile) && new FileInfo(result.OutputFile).Length > 0)
                    return File.ReadAllText(result.OutputFile, Encoding.UTF8);
                return null;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
                return null;
            }
            finally
            {
                TryDelete(srcPath);
                TryDelete(outPath);
            }
        }

        private static void TryDelete(string path)
        {
            try { if (!string.IsNullOrEmpty(path) && File.Exists(path)) File.Delete(path); }
            catch { }
        }

        #region service sign processor (mô phỏng ExportXmlQD130 / frmSetting)
        internal bool VerifyServiceSignProcessorIsRunning()
        {
            bool valid = false;
            try
            {
                string exeSignPath = AppFilePathSignService();
                if (File.Exists(exeSignPath))
                {
                    if (IsProcessOpen("EMR.SignProcessor"))
                    {
                        valid = true;
                    }
                    else
                    {
                        ProcessStartInfo startInfo = new ProcessStartInfo();
                        startInfo.FileName = exeSignPath;
                        try
                        {
                            Process.Start(startInfo);
                            Thread.Sleep(500);
                            valid = true;
                        }
                        catch (Exception exx) { Inventec.Common.Logging.LogSystem.Warn(exx); }
                    }
                }
            }
            catch (Exception ex) { Inventec.Common.Logging.LogSystem.Warn(ex); }
            return valid;
        }

        private string AppFilePathSignService()
        {
            try
            {
                return Path.Combine(Path.Combine(Path.Combine(Application.StartupPath, "Integrate"), "EMR.SignProcessor"), "EMR.SignProcessor.exe");
            }
            catch (IOException exception)
            {
                Inventec.Common.Logging.LogSystem.Warn("Error temp file: " + exception.Message);
                return "";
            }
        }

        private bool IsProcessOpen(string name)
        {
            foreach (Process p in Process.GetProcesses())
            {
                if (p.ProcessName == name || p.ProcessName == string.Format("{0}.exe", name)
                    || p.ProcessName == string.Format("{0} (32 bit)", name) || p.ProcessName == string.Format("{0}.exe (32 bit)", name))
                    return true;
            }
            return false;
        }
        #endregion
    }
}
