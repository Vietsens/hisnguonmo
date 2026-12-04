using HIS.Desktop.LocalStorage.HisConfig;
using HIS.Desktop.Plugins.ImpMestCreate.ADO;
using System;

namespace HIS.Desktop.Plugins.ImpMestCreate
{
    /// <summary>
    /// Task 45034 (origin 44453): keep the import VAT in the price policy when the sale price is auto-rounded.
    /// Active only when AutoRoundExpPriceOption (00586) = 1/2/3 AND IsKeepImpVatWhenAutoRoundExpPrice = 1.
    /// Otherwise the old behavior is kept (task 45071): VAT = 0, price = rounded sale price.
    /// </summary>
    public partial class UCImpMestCreate
    {
        private const string KEEP_IMP_VAT__CONFIG_KEY = "HIS.Desktop.Plugins.ImpMestCreate.IsKeepImpVatWhenAutoRoundExpPrice";
        private const string KEEP_IMP_VAT__ROUND_OPTION_KEY = "HIS.Desktop.Plugins.ImpMestCreate.AutoRoundExpPriceOption";

        /// <summary>
        /// EXP_PRICE is stored as NUMBER(19,4).
        /// </summary>
        private const int KEEP_IMP_VAT__PRICE_SCALE = 4;

        /// <summary>
        /// A sale price rebuilt from a saved policy (price x (1 + VAT)) may drift by ~0.00006 because the price
        /// was cut to 4 decimals. Round to 3 decimals first so round-up/down does not jump one unit (17847.00004 -> 17848).
        /// </summary>
        private const int KEEP_IMP_VAT__PRE_ROUND_SCALE = 3;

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
                Inventec.Common.Logging.LogSystem.Error(ex);
                return false;
            }
        }

        /// <summary>
        /// Price and VAT written to the price policy while the sale price is rounded (00586 = 1/2/3).
        /// Key off: VAT = 0, price = sale price (old behavior).
        /// Key on: VAT = import VAT, price after VAT = rounded sale price, price = sale price / (1 + VAT).
        /// </summary>
        private void GetRoundedPatyPrice(VHisServicePatyADO paty, out decimal expPrice, out decimal expVatRatio)
        {
            expPrice = paty.PRICE;
            expVatRatio = 0;
            try
            {
                if (!IsKeepImpVatWhenAutoRound())
                    return;

                decimal impVatRatio = this.currrentServiceAdo != null ? this.currrentServiceAdo.IMP_VAT_RATIO : 0;
                if (impVatRatio <= 0)
                    return;

                expVatRatio = impVatRatio;
                expPrice = Math.Round(paty.PRICE / (1 + impVatRatio), KEEP_IMP_VAT__PRICE_SCALE, MidpointRounding.AwayFromZero);
            }
            catch (Exception ex)
            {
                expPrice = paty.PRICE;
                expVatRatio = 0;
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        /// <summary>
        /// Remove the storage drift before rounding up/down. Applied only when the keep-VAT key is on
        /// and the configured decimal places are fewer than 3.
        /// </summary>
        private decimal PreRoundForKeepImpVat(decimal value, double decimalPlaces)
        {
            try
            {
                if (decimalPlaces >= KEEP_IMP_VAT__PRE_ROUND_SCALE || !IsKeepImpVatWhenAutoRound())
                    return value;
                return Math.Round(value, KEEP_IMP_VAT__PRE_ROUND_SCALE, MidpointRounding.AwayFromZero);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
                return value;
            }
        }
    }
}
