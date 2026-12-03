using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using HIS.Desktop.LocalStorage.HisConfig;
using HIS.Desktop.LocalStorage.LocalData;
using Inventec.Desktop.Common.LanguageManager;
using System;
using System.Windows.Forms;

namespace HIS.Desktop.Plugins.HisMedicinePaty
{
    /// <summary>
    /// Task 45034 (origin 44453). Active only when AutoRoundExpPriceOption (00586) = 1/2/3 AND
    /// IsKeepImpVatWhenAutoRoundExpPrice = 1; key off leaves the form exactly as before.
    /// - "Price after VAT" grid column is formatted with thousand separators and 2 decimals (display only).
    /// - The editor gets an extra "Price after VAT" spin: typing it back-calculates the price = price after VAT / (1 + VAT).
    ///   Only price and VAT are saved, as before.
    /// </summary>
    public partial class frmHisMedicinePaty
    {
        private const string KEEP_IMP_VAT__CONFIG_KEY = "HIS.Desktop.Plugins.ImpMestCreate.IsKeepImpVatWhenAutoRoundExpPrice";
        private const string KEEP_IMP_VAT__ROUND_OPTION_KEY = "HIS.Desktop.Plugins.ImpMestCreate.AutoRoundExpPriceOption";
        private const string KEEP_IMP_VAT__PRICE_AFTER_VAT_FORMAT = "#,##0.00";
        private const int KEEP_IMP_VAT__PRICE_SCALE = 4;
        private const int KEEP_IMP_VAT__PRICE_AFTER_VAT_SCALE = 2;
        private const decimal KEEP_IMP_VAT__MAX_PRICE = 999999999999999m;

        private SpinEdit spPriceAfterVat;
        private LayoutControlItem lciPriceAfterVat;
        private bool isSyncingPriceAfterVat;

        private void InitKeepImpVat()
        {
            try
            {
                if (!IsKeepImpVatWhenAutoRound())
                    return;
                FormatPriceAfterVatColumn();
                AddPriceAfterVatEditor();
                SyncPriceAfterVatFromPrice();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private bool IsKeepImpVatWhenAutoRound()
        {
            try
            {
                long roundOption = Inventec.Common.TypeConvert.Parse.ToInt64(HisConfigs.Get<string>(KEEP_IMP_VAT__ROUND_OPTION_KEY));
                if (roundOption != 1 && roundOption != 2 && roundOption != 3)
                    return false;
                return HisConfigs.Get<string>(KEEP_IMP_VAT__CONFIG_KEY) == "1";
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
                return false;
            }
        }

        private void FormatPriceAfterVatColumn()
        {
            try
            {
                this.gridColumn9.UnboundType = DevExpress.Data.UnboundColumnType.Decimal;
                this.gridColumn9.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
                this.gridColumn9.DisplayFormat.FormatString = KEEP_IMP_VAT__PRICE_AFTER_VAT_FORMAT;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void AddPriceAfterVatEditor()
        {
            try
            {
                this.spPriceAfterVat = new SpinEdit();
                this.spPriceAfterVat.Name = "spPriceAfterVat";
                this.spPriceAfterVat.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
                this.spPriceAfterVat.Properties.MaxLength = 15;
                this.spPriceAfterVat.Properties.MinValue = 0;
                this.spPriceAfterVat.Properties.MaxValue = KEEP_IMP_VAT__MAX_PRICE;
                this.spPriceAfterVat.StyleController = this.lcEditorInfo;

                this.lcEditorInfo.BeginUpdate();
                try
                {
                    string caption = Inventec.Common.Resource.Get.Value("frmHisMedicinePaty.lciPriceAfterVat.Text", Resources.ResourceLanguageManager.LanguageResource, LanguageManager.GetCulture());
                    this.lciPriceAfterVat = this.lcEditorInfo.AddItem(caption, this.spPriceAfterVat, this.lciRatio, DevExpress.XtraLayout.Utils.InsertType.Bottom);
                    this.lciPriceAfterVat.Name = "lciPriceAfterVat";
                    this.lciPriceAfterVat.AppearanceItemCaption.Options.UseTextOptions = true;
                    this.lciPriceAfterVat.AppearanceItemCaption.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
                    this.lciPriceAfterVat.TextAlignMode = TextAlignModeItem.CustomSize;
                    this.lciPriceAfterVat.TextSize = this.lciRatio.TextSize;
                    this.lciPriceAfterVat.TextToControlDistance = this.lciRatio.TextToControlDistance;
                }
                finally
                {
                    this.lcEditorInfo.EndUpdate();
                }

                this.spPrice.EditValueChanged += PriceOrVat_EditValueChanged;
                this.spVATs.EditValueChanged += PriceOrVat_EditValueChanged;
                this.spPriceAfterVat.EditValueChanged += spPriceAfterVat_EditValueChanged;
                this.spPriceAfterVat.KeyUp += spPriceAfterVat_KeyUp;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private decimal GetEditorVatRatio()
        {
            return this.spVATs.EditValue == null ? 0 : this.spVATs.Value / 100;
        }

        /// <summary>
        /// Price or VAT changed: keep the price, recalculate price after VAT.
        /// </summary>
        private void PriceOrVat_EditValueChanged(object sender, EventArgs e)
        {
            try
            {
                SyncPriceAfterVatFromPrice();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void SyncPriceAfterVatFromPrice()
        {
            if (this.spPriceAfterVat == null || this.isSyncingPriceAfterVat)
                return;
            try
            {
                this.isSyncingPriceAfterVat = true;
                if (this.spPrice.EditValue == null)
                    this.spPriceAfterVat.EditValue = null;
                else
                    this.spPriceAfterVat.EditValue = Math.Round(this.spPrice.Value * (1 + GetEditorVatRatio()), KEEP_IMP_VAT__PRICE_AFTER_VAT_SCALE, MidpointRounding.AwayFromZero);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
            finally
            {
                this.isSyncingPriceAfterVat = false;
            }
        }

        /// <summary>
        /// Price after VAT typed: back-calculate the price = price after VAT / (1 + VAT).
        /// </summary>
        private void spPriceAfterVat_EditValueChanged(object sender, EventArgs e)
        {
            if (this.isSyncingPriceAfterVat || this.spPriceAfterVat.EditValue == null)
                return;
            try
            {
                this.isSyncingPriceAfterVat = true;
                this.spPrice.EditValue = Math.Round(this.spPriceAfterVat.Value / (1 + GetEditorVatRatio()), KEEP_IMP_VAT__PRICE_SCALE, MidpointRounding.AwayFromZero);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
            finally
            {
                this.isSyncingPriceAfterVat = false;
            }
        }

        private void spPriceAfterVat_KeyUp(object sender, KeyEventArgs e)
        {
            try
            {
                if (e.KeyCode != Keys.Enter)
                    return;
                if (this.ActionType == GlobalVariables.ActionAdd)
                    this.btnAdd.Focus();
                else
                    this.btnEdit.Focus();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }
    }
}
