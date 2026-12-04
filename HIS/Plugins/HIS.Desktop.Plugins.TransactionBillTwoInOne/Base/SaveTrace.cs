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
using System.Diagnostics;

namespace HIS.Desktop.Plugins.TransactionBillTwoInOne.Base
{
    /// <summary>
    /// Ghi vet tung buoc cua luong Luu (thanh toan 2 so) kem so ms tinh tu luc bam nut,
    /// de doc log biet chinh xac dung/treo o buoc nao. Loc log theo tien to [LUU_2SO].
    /// Khong ghi thong tin nhan dang benh nhan.
    /// </summary>
    internal static class SaveTrace
    {
        private const string PREFIX = "[LUU_2SO] ";
        private static Stopwatch stopwatch = new Stopwatch();

        internal static void Start(string action)
        {
            try
            {
                stopwatch.Restart();
                Inventec.Common.Logging.LogSystem.Info(PREFIX + "BAT DAU " + action);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        internal static void Step(string message)
        {
            try
            {
                Inventec.Common.Logging.LogSystem.Info(PREFIX + "+" + stopwatch.ElapsedMilliseconds + "ms " + message);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        internal static string Value(object value)
        {
            return value == null ? "null" : value.ToString();
        }

        /// <summary>Ghi ten cac o dang bi validate bao loi (o do) khi bam Luu ma khong qua kiem tra.</summary>
        internal static void InvalidControls(DevExpress.XtraEditors.DXErrorProvider.DXValidationProvider provider)
        {
            try
            {
                string names = "";
                if (provider != null)
                {
                    foreach (var control in provider.GetInvalidControls())
                    {
                        names += (control != null ? control.Name : "null") + "; ";
                    }
                }
                Step("DUNG: validate khong qua, o loi = " + names);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }
    }
}
