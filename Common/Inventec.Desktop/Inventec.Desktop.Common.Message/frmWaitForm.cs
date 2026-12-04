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
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using DevExpress.XtraWaitForm;
using Inventec.Desktop.Common.LibraryMessage;

namespace Inventec.Desktop.Common.Message
{
    public partial class frmWaitForm : WaitForm
    {
        /// <summary>
        /// Luồng tạo form (luồng splash của DevExpress). Chỉ luồng này được tạo handle cho form.
        /// </summary>
        private readonly int ownerThreadId = Thread.CurrentThread.ManagedThreadId;

        public frmWaitForm()
        {
            InitializeComponent();
            this.progressPanel1.AutoHeight = true;
        }
        public frmWaitForm(int frameCount)
            : this()
        {
            this.progressPanel1.FrameCount = frameCount;
        }

        #region Thread safety (HTBC-220)

        /// <summary>
        /// Form chờ chạy trên luồng splash riêng. Nếu luồng khác (luồng UI, luồng đếm giờ của WaitingManager)
        /// chạm vào Handle đúng lúc luồng splash vừa hủy cửa sổ thì WinForms sẽ tạo lại handle trên luồng lạ;
        /// khi đó luồng splash gọi Dispose() trong lúc cờ "đang tạo handle" còn bật -> InvalidOperationException
        /// trên luồng nền -> .NET kết thúc tiến trình HIS.exe. Chặn tạo handle từ luồng khác luồng sở hữu.
        /// </summary>
        protected override void CreateHandle()
        {
            if (Thread.CurrentThread.ManagedThreadId != ownerThreadId)
            {
                Inventec.Common.Logging.LogSystem.Warn("frmWaitForm: bo qua CreateHandle tu luong " + Thread.CurrentThread.ManagedThreadId + " (luong so huu " + ownerThreadId + ")");
                return;
            }
            base.CreateHandle();
        }

        /// <summary>
        /// DevExpress gọi Dispose() ở finally của luồng splash; exception tại đây không ai bắt và làm chết HIS.exe.
        /// </summary>
        protected override void Dispose(bool disposing)
        {
            try
            {
                if (disposing && (components != null))
                {
                    components.Dispose();
                }
                base.Dispose(disposing);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn("frmWaitForm.Dispose loi (da bo qua de khong tat phan mem). Luong " + Thread.CurrentThread.ManagedThreadId, ex);
            }
        }

        #endregion

        #region Overrides

        public override void SetCaption(string caption)
        {
            base.SetCaption(caption);
            this.progressPanel1.Caption = caption;
        }
        public override void SetDescription(string description)
        {
            base.SetDescription(description);
            this.progressPanel1.Description = description;
        }
        public override void ProcessCommand(Enum cmd, object arg)
        {
            base.ProcessCommand(cmd, arg);
            WaitFormCommand command = (WaitFormCommand)cmd;
            if (command == WaitFormCommand.Activate) // && !this.Visible)
                this.Show();
            else if (command == WaitFormCommand.Deactivate) // && this.Visible)
                this.Hide();
        }

        #endregion

        public enum WaitFormCommand
        {
            Activate,
            Deactivate
        }
    }
}
