using Inventec.Core;
using System;
using System.Windows.Forms;

namespace HIS.Desktop.Plugins.ExpMestSaleTransactionList
{
    /// <summary>
    /// 60759 - Huy duyet, huy thuc xuat, huy thuc nhap phieu cua thang da qua.
    ///
    /// Khi bat khoa MOS.HIS_MEDI_STOCK.RESTRICT_CANCEL_PAST_MONTH_SLIP, Backend GIU LAI thao tac huy phieu cua thang da qua
    /// (nguoi co quyen nhung chua gui ly do) va tra ma HisExpMest_PhieuThangDaQua_CanNhapLyDoHuy hoac
    /// HisImpMest_PhieuThangDaQua_CanNhapLyDoHuy. Man hinh hoi ly do, dong y thi goi lai dung thao tac do kem CancelReason.
    /// Vien chua bat khoa thi Backend khong bao gio tra ma nay nen nhanh nay khong chay.
    /// </summary>
    internal static class PastMonthCancelReason
    {
        private const string MESSAGE_CODE__EXP = "HisExpMest_PhieuThangDaQua_CanNhapLyDoHuy";
        private const string MESSAGE_CODE__IMP = "HisImpMest_PhieuThangDaQua_CanNhapLyDoHuy";
        private const int MAX_LENGTH = 500;

        /// <summary>
        /// Thao tac vua roi co bi giu lai vi can nhap ly do huy phieu cua thang da qua hay khong.
        /// </summary>
        internal static bool IsNeedReason(CommonParam param)
        {
            try
            {
                return param != null && param.MessageCodes != null
                    && (param.MessageCodes.Contains(MESSAGE_CODE__EXP) || param.MessageCodes.Contains(MESSAGE_CODE__IMP));
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
                return false;
            }
        }

        //Param cua lan hoi ly do gan nhat ma nguoi dung bam Huy bo (chi so sanh tham chieu, khong giu song doi tuong)
        private static WeakReference canceledParam;

        /// <summary>
        /// Nguoi dung da bam Huy bo o hop nhap ly do cua thao tac dung param nay hay chua.
        /// Man hinh dung de DUNG thao tac ma khong hien thong bao "Xu ly that bai" (nguoi dung tu bo, khong phai loi).
        /// </summary>
        internal static bool IsCanceled(CommonParam param)
        {
            try
            {
                WeakReference r = canceledParam;
                return param != null && r != null && Object.ReferenceEquals(r.Target, param);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
                return false;
            }
        }

        /// <summary>
        /// Hoi ly do huy. Tra ve ly do (da bo khoang trang 2 dau) neu nguoi dung bam Dong y, null neu bam Huy bo.
        /// Ca 2 truong hop deu xoa thong bao "can nhap ly do" khoi param: day la buoc hoi them, khong phai loi.
        /// Bam Dong y: man hinh goi lai thao tac kem ly do.
        /// Bam Huy bo: IsCanceled(param) = true, man hinh dung thao tac va khong hien thong bao loi.
        /// Khong mo duoc hop nhap ly do (loi): tra lai thong bao cua Backend vao param de man hinh bao phieu chua duoc huy.
        /// </summary>
        internal static string AskReason(CommonParam param)
        {
            string reason = null;
            bool shown = false;
            canceledParam = null;
            System.Collections.Generic.List<string> oldMessages = null;
            try
            {
                //Noi bang khoang trang (GetMessage noi bang ". " nen mau ket thuc bang dau cham se bi 2 dau cham)
                string message = param != null && param.Messages != null ? String.Join(" ", param.Messages) : null;
                oldMessages = param != null && param.Messages != null ? new System.Collections.Generic.List<string>(param.Messages) : null;
                ClearMessage(param);
                //Cac man hinh thuong mo WaitingManager truoc khi goi API: an di de form cho khong che hop nhap ly do.
                //Khong hien lai sau khi hoi (co man hinh khong mo WaitingManager nen hien lai se treo form cho).
                try
                {
                    Inventec.Desktop.Common.Message.WaitingManager.Hide();
                }
                catch (Exception exHide)
                {
                    Inventec.Common.Logging.LogSystem.Warn(exHide);
                }
                reason = ShowDialog(message, out shown);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
                reason = null;
            }
            if (reason == null)
            {
                if (shown)
                {
                    canceledParam = new WeakReference(param);
                }
                else
                {
                    RestoreMessage(param, oldMessages);
                }
            }
            return reason;
        }

        private static void RestoreMessage(CommonParam param, System.Collections.Generic.List<string> oldMessages)
        {
            try
            {
                if (param == null || oldMessages == null || oldMessages.Count == 0)
                {
                    return;
                }
                if (param.Messages == null)
                {
                    param.Messages = new System.Collections.Generic.List<string>();
                }
                foreach (string m in oldMessages)
                {
                    if (!param.Messages.Contains(m))
                    {
                        param.Messages.Add(m);
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private static void ClearMessage(CommonParam param)
        {
            try
            {
                if (param == null)
                {
                    return;
                }
                if (param.Messages != null)
                {
                    param.Messages.Clear();
                }
                if (param.MessageCodes != null)
                {
                    param.MessageCodes.Clear();
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        /// <summary>
        /// Form cha cua hop nhap ly do: form dang active, khong co (nguoi dung vua chuyen sang ung dung khac trong luc goi API)
        /// thi lay form hien thi mo gan nhat cua HIS (bo qua form cho WaitForm/Splash). Khong co form nao thi tra null.
        /// </summary>
        private static Form GetOwnerForm()
        {
            try
            {
                Form active = Form.ActiveForm;
                if (IsOwnerCandidate(active, true))
                {
                    return active;
                }
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = Application.OpenForms.Count - 1; i >= 0; i--)
                    {
                        Form f = Application.OpenForms[i];
                        if (IsOwnerCandidate(f, pass == 0))
                        {
                            return f;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
            return null;
        }

        private static bool IsOwnerCandidate(Form f, bool mustEnabled)
        {
            if (f == null || f.IsDisposed || !f.Visible || !f.TopLevel || (mustEnabled && !f.Enabled))
            {
                return false;
            }
            string typeName = f.GetType().FullName ?? "";
            return typeName.IndexOf("WaitForm", StringComparison.OrdinalIgnoreCase) < 0
                && typeName.IndexOf("Splash", StringComparison.OrdinalIgnoreCase) < 0;
        }

        private static string ShowDialog(string message, out bool shown)
        {
            shown = false;
            Form dialog = new Form();
            try
            {
                DevExpress.XtraEditors.MemoEdit txtMessage = new DevExpress.XtraEditors.MemoEdit();
                DevExpress.XtraEditors.LabelControl lblReason = new DevExpress.XtraEditors.LabelControl();
                DevExpress.XtraEditors.MemoEdit txtReason = new DevExpress.XtraEditors.MemoEdit();
                DevExpress.XtraEditors.SimpleButton btnOk = new DevExpress.XtraEditors.SimpleButton();
                DevExpress.XtraEditors.SimpleButton btnCancel = new DevExpress.XtraEditors.SimpleButton();

                dialog.SuspendLayout();

                //Chieu cao theo noi dung va co chu nguoi dung dang dung (HIS cho chinh co chu toi 13pt), toi da 160px, dai hon thi cuon.
                string text = message ?? "";
                System.Drawing.Font font = DevExpress.Utils.AppearanceObject.DefaultFont ?? Control.DefaultFont;
                int lineHeight = font.Height;
                int textHeight = TextRenderer.MeasureText(text, font, new System.Drawing.Size(436, 0), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl).Height;
                int messageHeight = Math.Max(lineHeight * 2 + 8, Math.Min(160, textHeight + 10));
                int buttonHeight = Math.Max(24, lineHeight + 10);

                txtMessage.Text = text;
                txtMessage.Properties.ReadOnly = true;
                txtMessage.Properties.ScrollBars = ScrollBars.Vertical;
                txtMessage.Properties.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
                txtMessage.Properties.Appearance.BackColor = System.Drawing.SystemColors.Control;
                txtMessage.Properties.AppearanceReadOnly.BackColor = System.Drawing.SystemColors.Control;
                txtMessage.TabStop = false;
                txtMessage.Location = new System.Drawing.Point(12, 12);
                txtMessage.Size = new System.Drawing.Size(456, messageHeight);

                int y = txtMessage.Bottom + 8;
                lblReason.Text = "Lý do hủy (*):";
                lblReason.Location = new System.Drawing.Point(12, y);
                y += lineHeight + 6;

                txtReason.Location = new System.Drawing.Point(12, y);
                txtReason.Size = new System.Drawing.Size(456, Math.Max(80, lineHeight * 4 + 8));
                txtReason.Properties.MaxLength = MAX_LENGTH;
                y = txtReason.Bottom + 12;

                btnOk.Text = "Đồng ý";
                btnOk.Location = new System.Drawing.Point(312, y);
                btnOk.Size = new System.Drawing.Size(75, buttonHeight);
                btnOk.Click += (s, e) =>
                {
                    if (String.IsNullOrWhiteSpace(txtReason.Text))
                    {
                        DevExpress.XtraEditors.XtraMessageBox.Show("Vui lòng nhập lý do hủy.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        txtReason.Focus();
                        return;
                    }
                    dialog.DialogResult = DialogResult.OK;
                };

                btnCancel.Text = "Hủy bỏ";
                btnCancel.DialogResult = DialogResult.Cancel;
                btnCancel.Location = new System.Drawing.Point(393, y);
                btnCancel.Size = new System.Drawing.Size(75, buttonHeight);

                dialog.Text = "Lý do hủy phiếu của tháng đã qua";
                dialog.ClientSize = new System.Drawing.Size(480, y + buttonHeight + 12);
                dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
                dialog.MaximizeBox = false;
                dialog.MinimizeBox = false;
                dialog.Controls.AddRange(new Control[] { txtMessage, lblReason, txtReason, btnOk, btnCancel });
                dialog.CancelButton = btnCancel;
                dialog.Shown += (s, e) => txtReason.Focus();

                dialog.ResumeLayout(false);

                //Chi dinh form cha ro rang: khong co form cha thi hop bi gan vao cua so an cua WinForms o goc (0,0), khong co nut tren taskbar,
                //HIS bi khoa boi hop nhung nguoi dung khong thay hop.
                Form owner = GetOwnerForm();
                DialogResult result;
                if (owner != null)
                {
                    dialog.ShowInTaskbar = false;
                    dialog.StartPosition = FormStartPosition.CenterParent;
                    result = dialog.ShowDialog(owner);
                }
                else
                {
                    dialog.ShowInTaskbar = true;
                    dialog.TopMost = true;
                    dialog.StartPosition = FormStartPosition.CenterScreen;
                    result = dialog.ShowDialog();
                }
                shown = true;

                if (result == DialogResult.OK)
                {
                    string reason = txtReason.Text.Trim();
                    return reason.Length > MAX_LENGTH ? reason.Substring(0, MAX_LENGTH) : reason;
                }
                return null;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
                return null;
            }
            finally
            {
                dialog.Dispose();
            }
        }
    }
}
