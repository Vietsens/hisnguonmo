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
using System.Drawing;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using HIS.UC.AddressCombo.ADO;
using HIS.Desktop.LocalStorage.BackendData;
using HIS.Desktop.Utility;
using HIS.Desktop.Plugins.Library.RegisterConfig;

namespace HIS.UC.AddressCombo
{
    public partial class UCAddressCombo : UserControlBase
    {
        /// <summary>
        /// Dữ liệu địa chỉ của lần SetValue gần nhất (dùng để giữ Tỉnh/Huyện/Xã lấy từ thẻ BHYT/CCCD)
        /// </summary>
        private UCAddressADO lastSetValueData;

        public bool IsNotCheckToggleAddress { get; private set; }

        public void SetValue(UCAddressADO data)
        {
            try
            {
                Inventec.Common.Logging.LogSystem.Debug("UCAddressADO: SetValue___" + Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => data), data));
                //VHHT-176: hồ sơ BN cũ chỉ có chữ địa chỉ, không có Tỉnh/Huyện/Xã -> không xóa Tỉnh/Xã vừa lấy từ thẻ BHYT/CCCD
                data = this.KeepAdministrativeUnitOfPreviousData(data, this.lastSetValueData);
                this.lastSetValueData = data;
                #region ---refesh ---
                ClearDataAddress();
                this.txtPhone.Text = "";
                this.IsPressEnter = false;
                #endregion

                if (data != null)
                {
                    if (data._FocusNextUserControl != null)
                        this.dlgFocusNextUserControl = data._FocusNextUserControl;
                    if (HisConfigCFG.HideAddressLevel)
                    {
                        IsNotCheckToggleAddress = true;
                        togChangeStructAdress.IsOn = true;
                        this.workingCommuneADO = workingCommuneADONoDistrict;
                        SetDefaultDataToControl(true);
                        LoadSourceNoDistrict();
                        IsNotCheckToggleAddress = false;
                        if (dlgReloadData != null)
                            dlgReloadData(IsChangeStrucAdreess);
                        SetValueNew(data);
                        return;
                    }
                    if ((string.IsNullOrEmpty(data.District_Code) && string.IsNullOrEmpty(data.District_Name) && IsChangeStrucAdreess) || data.IsNoDistrict || (string.IsNullOrEmpty(data.District_Code) && !string.IsNullOrEmpty(data.Province_Code) && !string.IsNullOrEmpty(data.Commune_Code)))
                    {
                        if (!togChangeStructAdress.IsOn)
                        {
                            IsNotCheckToggleAddress = true;
                            togChangeStructAdress.IsOn = true;
                            this.workingCommuneADO = workingCommuneADONoDistrict;
                            SetDefaultDataToControl(true);
                            LoadSourceNoDistrict();
                            IsNotCheckToggleAddress = false;
                            if (dlgReloadData != null)
                                dlgReloadData(IsChangeStrucAdreess);
                        }
                        SetValueNew(data);
                        return;
                    }
                    IsNotCheckToggleAddress = true;
                    togChangeStructAdress.IsOn = false;
                    this.workingCommuneADO = BackendDataWorker.Get<HIS.Desktop.LocalStorage.BackendData.ADO.CommuneADO>().Where(o => o.IS_NO_DISTRICT == null).ToList();
                    SetDefaultDataToControl(true);
                    IsChangeValueMember = false;
                    IsNotCheckToggleAddress = false;
                    if (dlgReloadData != null)
                        dlgReloadData(IsChangeStrucAdreess);
                    var province = BackendDataWorker.Get<SDA.EFMODEL.DataModels.V_SDA_PROVINCE>().Where(o => o.IS_ACTIVE == IMSys.DbConfig.SDA_RS.COMMON.IS_ACTIVE__TRUE).ToList().FirstOrDefault(o => o.PROVINCE_NAME == data.Province_Name);
                    if (province != null)
                    {
                        this.txtProvinceCode.Text = province.PROVINCE_CODE;
                        this.cboProvince.EditValue = province.PROVINCE_CODE;
                    }
                    var district = BackendDataWorker.Get<SDA.EFMODEL.DataModels.V_SDA_DISTRICT>().Where(o => o.IS_ACTIVE == IMSys.DbConfig.SDA_RS.COMMON.IS_ACTIVE__TRUE).ToList().FirstOrDefault(o => ((o.INITIAL_NAME + " " + o.DISTRICT_NAME) == data.District_Name || o.DISTRICT_NAME == data.District_Name || o.DISTRICT_CODE == data.District_Code) && o.PROVINCE_CODE == data.Province_Code);
                    if (district != null)
                    {
                        this.LoadHuyenCombo("", district.PROVINCE_CODE, false);
                        this.txtDistrictCode.Text = district.DISTRICT_CODE;
                        this.cboDistrict.EditValue = district.DISTRICT_CODE;
                    }
                    var commune = BackendDataWorker.Get<SDA.EFMODEL.DataModels.V_SDA_COMMUNE>().Where(o => o.IS_ACTIVE == IMSys.DbConfig.SDA_RS.COMMON.IS_ACTIVE__TRUE).ToList().FirstOrDefault(o =>
                    ((o.INITIAL_NAME + " " + o.COMMUNE_NAME) == data.Commune_Name || o.COMMUNE_NAME == data.Commune_Name)
                    && ((o.DISTRICT_INITIAL_NAME + " " + o.DISTRICT_NAME) == data.District_Name || o.DISTRICT_NAME == data.District_Name));
                    if (commune != null)
                    {
                        this.LoadXaCombo("", IsChangeStrucAdreess ? commune.PROVINCE_CODE : commune.DISTRICT_CODE, false);
                        this.txtCommuneCode.Text = commune.COMMUNE_CODE;
                        this.cboCommune.EditValue = commune.COMMUNE_CODE;
                        this.cboTHX.EditValue = "C" + commune.ID;//ID_RAW
                        bool isSearchOrderByXHT = HIS.Desktop.LocalStorage.HisConfig.HisConfigs.Get<string>("HIS_DESKTOP_REGISTER__SEARCH_CODE__X/H/T") == "1" ? true : false;

                        this.txtMaTHX.Text = isSearchOrderByXHT ? String.Format("{0}{1}{2}", commune.SEARCH_CODE, district != null ? district.SEARCH_CODE : null, province != null ? province.SEARCH_CODE : null) : String.Format("{0}{1}{2}", province != null ? province.SEARCH_CODE : null, district != null ? district.SEARCH_CODE : null, commune.SEARCH_CODE);
                    }
                    else if (data.Province_Code != null && data.District_Code != null)
                    {
                        if (String.IsNullOrEmpty(data.Commune_Code))
                        {
                            var dist = BackendDataWorker.Get<SDA.EFMODEL.DataModels.V_SDA_DISTRICT>().Where(o => o.IS_ACTIVE == IMSys.DbConfig.SDA_RS.COMMON.IS_ACTIVE__TRUE).ToList().FirstOrDefault(o =>
                    (o.DISTRICT_CODE == data.District_Code && o.PROVINCE_CODE == data.Province_Code));

                            if (dist != null)
                            {
                                var com = workingCommuneADO.FirstOrDefault(o =>
                        o.ID == -dist.ID);
                                if (com != null)
                                {
                                    this.cboTHX.EditValue = "C" + com.ID;
                                    this.txtMaTHX.Text = com.SEARCH_CODE_COMMUNE;
                                }
                            }
                        }
                    }
                    else if (data.Commune_Code != null && data.District_Code != null)
                    {
                        var communeTHX = workingCommuneADO.FirstOrDefault(o =>
                        (o.SEARCH_CODE_COMMUNE) == (province.SEARCH_CODE + district.SEARCH_CODE)
                        && o.ID < 0);
                        if (communeTHX != null)
                        {
                            this.cboTHX.EditValue = communeTHX.ID_RAW;
                            this.txtMaTHX.Text = communeTHX.SEARCH_CODE_COMMUNE;
                        }
                    }

                    if (HIS.Desktop.Plugins.Library.RegisterConfig.AppConfigs.IsShowLineFirstAddress == 2)
                    {
                        this.txtAddress2.Text = data.Address;
                        this.txtAddress.Text = data.Phone;
                    }
                    else
                    {
                        this.txtAddress.Text = data.Address;
                    }
                    this.txtPhone.Text = data.Phone;
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private UCAddressADO KeepAdministrativeUnitOfPreviousData(UCAddressADO data, UCAddressADO previousData)
        {
            UCAddressADO result = data;
            try
            {
                if (data == null || previousData == null)
                    return result;
                if (!HasAdministrativeUnit(previousData))
                    return result;
                if (String.IsNullOrWhiteSpace(previousData.Address))
                    return result;
                //Chỉ giữ khi chữ địa chỉ mới nằm trong địa chỉ vừa gán (cùng một BN) để không mang địa chỉ BN trước sang BN sau
                string newAddress = (data.Address ?? "").Trim().ToLower();
                if (String.IsNullOrEmpty(newAddress) || !previousData.Address.Trim().ToLower().Contains(newAddress))
                    return result;

                if (!HasAdministrativeUnit(data))
                {
                    result = new UCAddressADO();
                    result.Province_Code = previousData.Province_Code;
                    result.Province_Name = previousData.Province_Name;
                    result.District_Code = previousData.District_Code;
                    result.District_Name = previousData.District_Name;
                    result.Commune_Code = previousData.Commune_Code;
                    result.Commune_Name = previousData.Commune_Name;
                    result.IsNoDistrict = previousData.IsNoDistrict;
                    result.Address = previousData.Address;
                    result.Phone = !String.IsNullOrWhiteSpace(data.Phone) ? data.Phone : previousData.Phone;
                    result.PatientId = data.PatientId;
                    result._FocusNextUserControl = data._FocusNextUserControl;
                    Inventec.Common.Logging.LogSystem.Debug("UCAddressADO: Du lieu moi khong co Tinh/Huyen/Xa -> giu Tinh/Huyen/Xa va dia chi cua lan gan truoc");
                    return result;
                }

                //VHHT-176 (04/12): hồ sơ BN cũ có Tỉnh nhưng Xã trống hoặc là xã cũ trước sáp nhập (không có trong danh mục xã 2 cấp)
                //-> Xã/T-H-X trống. Lần gán trước (thẻ BHYT/CCCD) cùng Tỉnh và có Xã hợp lệ -> lấy Tỉnh/Xã của thẻ, giữ chữ địa chỉ + điện thoại của hồ sơ.
                string provinceCode = ResolveProvinceCode(data);
                string previousProvinceCode = ResolveProvinceCode(previousData);
                if (String.IsNullOrEmpty(provinceCode) || provinceCode != previousProvinceCode)
                    return result;
                if (!IsCommuneMissing(data, provinceCode))
                    return result;
                if (FindCommuneNoDistrict(previousProvinceCode, previousData.Commune_Name) == null)
                    return result;

                result = new UCAddressADO();
                result.Province_Code = previousData.Province_Code;
                result.Province_Name = previousData.Province_Name;
                result.District_Code = previousData.District_Code;
                result.District_Name = previousData.District_Name;
                result.Commune_Code = previousData.Commune_Code;
                result.Commune_Name = previousData.Commune_Name;
                result.IsNoDistrict = previousData.IsNoDistrict;
                result.Address = data.Address;
                result.Phone = !String.IsNullOrWhiteSpace(data.Phone) ? data.Phone : previousData.Phone;
                result.PatientId = data.PatientId;
                result._FocusNextUserControl = data._FocusNextUserControl;
                Inventec.Common.Logging.LogSystem.Debug("UCAddressADO: Ho so cung Tinh nhung khong co Xa hop le -> lay Tinh/Xa cua lan gan truoc, giu dia chi + dien thoai cua ho so");
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
                result = data;
            }
            return result;
        }

        private bool HasAdministrativeUnit(UCAddressADO data)
        {
            return !String.IsNullOrWhiteSpace(data.Province_Code) || !String.IsNullOrWhiteSpace(data.Province_Name)
                || !String.IsNullOrWhiteSpace(data.District_Code) || !String.IsNullOrWhiteSpace(data.District_Name)
                || !String.IsNullOrWhiteSpace(data.Commune_Code) || !String.IsNullOrWhiteSpace(data.Commune_Name);
        }

        private string NormalizeProvinceName(string provinceName)
        {
            return (provinceName ?? "").ToLower().Replace("thành phố", "").Replace("tỉnh", "").Trim();
        }

        /// <summary>
        /// Mã tỉnh của dữ liệu địa chỉ: lấy Province_Code, không có thì dò theo tên tỉnh trong danh mục.
        /// </summary>
        private string ResolveProvinceCode(UCAddressADO data)
        {
            if (data == null)
                return null;
            if (!String.IsNullOrWhiteSpace(data.Province_Code))
                return data.Province_Code.Trim();
            if (String.IsNullOrWhiteSpace(data.Province_Name))
                return null;
            string provinceName = NormalizeProvinceName(data.Province_Name);
            var province = BackendDataWorker.Get<SDA.EFMODEL.DataModels.V_SDA_PROVINCE>().FirstOrDefault(o => o.IS_ACTIVE == IMSys.DbConfig.SDA_RS.COMMON.IS_ACTIVE__TRUE
                && (o.PROVINCE_NAME == data.Province_Name || NormalizeProvinceName(o.PROVINCE_NAME) == provinceName));
            return province != null ? province.PROVINCE_CODE : null;
        }

        /// <summary>
        /// Tìm xã trong danh mục xã 2 cấp (IS_NO_DISTRICT = 1) của tỉnh theo tên, giống cách SetValueNew dò xã.
        /// </summary>
        private SDA.EFMODEL.DataModels.V_SDA_COMMUNE FindCommuneNoDistrict(string provinceCode, string communeName)
        {
            if (String.IsNullOrWhiteSpace(provinceCode) || String.IsNullOrWhiteSpace(communeName))
                return null;
            return BackendDataWorker.Get<SDA.EFMODEL.DataModels.V_SDA_COMMUNE>().FirstOrDefault(o => o.IS_ACTIVE == IMSys.DbConfig.SDA_RS.COMMON.IS_ACTIVE__TRUE
                && ((o.INITIAL_NAME + " " + o.COMMUNE_NAME) == communeName || o.COMMUNE_NAME == communeName)
                && o.PROVINCE_CODE == provinceCode && o.IS_NO_DISTRICT == 1);
        }

        /// <summary>
        /// Hồ sơ không có Xã, hoặc viện dùng địa chỉ 2 cấp mà Xã của hồ sơ (xã cũ trước sáp nhập) không có trong danh mục xã 2 cấp.
        /// </summary>
        private bool IsCommuneMissing(UCAddressADO data, string provinceCode)
        {
            if (String.IsNullOrWhiteSpace(data.Commune_Code) && String.IsNullOrWhiteSpace(data.Commune_Name))
                return true;
            return HisConfigCFG.HideAddressLevel && FindCommuneNoDistrict(provinceCode, data.Commune_Name) == null;
        }

        private void SetValueNew(UCAddressADO data)
        {
            try
            {
                var provinceSource = cboProvince.Properties.DataSource as List<SDA.EFMODEL.DataModels.V_SDA_PROVINCE>;
                SDA.EFMODEL.DataModels.V_SDA_PROVINCE province = null;
                //VHHT-176: hồ sơ BN cũ không có tên tỉnh (Province_Name = null) -> không so khớp theo tên để tránh NullReferenceException
                if (provinceSource != null && !String.IsNullOrWhiteSpace(data.Province_Name))
                {
                    string provinceName = NormalizeProvinceName(data.Province_Name);
                    province = provinceSource.FirstOrDefault(o => o.PROVINCE_NAME == data.Province_Name || NormalizeProvinceName(o.PROVINCE_NAME) == provinceName);
                }
                if (provinceSource != null && province == null && !String.IsNullOrWhiteSpace(data.Province_Code))
                {
                    province = provinceSource.FirstOrDefault(o => o.PROVINCE_CODE == data.Province_Code);
                }
                if (province != null)
                {
                    this.txtProvinceCode.Text = province.PROVINCE_CODE;
                    this.cboProvince.EditValue = province.PROVINCE_CODE;
                }
                var commune = BackendDataWorker.Get<SDA.EFMODEL.DataModels.V_SDA_COMMUNE>().Where(o => o.IS_ACTIVE == IMSys.DbConfig.SDA_RS.COMMON.IS_ACTIVE__TRUE).ToList().FirstOrDefault(o =>
                ((o.INITIAL_NAME + " " + o.COMMUNE_NAME) == data.Commune_Name || o.COMMUNE_NAME == data.Commune_Name)
                && o.PROVINCE_CODE == (this.cboProvince.EditValue != null ? this.cboProvince.EditValue.ToString() : "") && o.IS_NO_DISTRICT == 1);
                if (commune != null)
                {
                    this.LoadXaCombo("", commune.PROVINCE_CODE, false, true);
                    this.txtDistrictCode.Text = commune.COMMUNE_CODE;
                    this.cboDistrict.EditValue = commune.COMMUNE_CODE;
                    this.cboTHX.EditValue = "C" + commune.ID;//ID_RAW
                    bool isSearchOrderByXHT = HIS.Desktop.LocalStorage.HisConfig.HisConfigs.Get<string>("HIS_DESKTOP_REGISTER__SEARCH_CODE__X/H/T") == "1" ? true : false;

                    this.txtMaTHX.Text = isSearchOrderByXHT ? String.Format("{0}{1}", commune.SEARCH_CODE, province != null ? province.SEARCH_CODE : null) : String.Format("{0}{1}{2}", province != null ? province.SEARCH_CODE : null, null, commune.SEARCH_CODE);
                }
                else if (province != null)
                {
                    this.LoadXaCombo("", province.PROVINCE_CODE, false, true);
                }

                if (HIS.Desktop.Plugins.Library.RegisterConfig.AppConfigs.IsShowLineFirstAddress == 2)
                {
                    this.txtAddress2.Text = data.Address;
                    this.txtAddress.Text = data.Phone;
                }
                else
                {
                    this.txtAddress.Text = data.Address;
                }
                this.txtPhone.Text = data.Phone;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }

        }

        public UCAddressADO GetValue()
        {
            if (!ValidateRequiredField())
                return null;
            UCAddressADO getData = new UCAddressADO();
            try
            {
                if (!IsChangeStrucAdreess)
                {
                    // getData.Commune_Code = txtCommuneCode.Text.Trim();
                    getData.Commune_Code = (string)(cboCommune.EditValue ?? "");
                    getData.Commune_Name = cboCommune.Text;
                    //getData.District_Code = txtDistrictCode.Text.Trim();
                    getData.District_Code = (string)(cboDistrict.EditValue ?? "");
                    getData.District_Name = cboDistrict.Text;
                }
                else
                {
                    getData.Commune_Code = (string)(cboDistrict.EditValue ?? "");
                    getData.Commune_Name = cboDistrict.Text;
                }
                //getData.Province_Code = txtProvinceCode.Text.Trim();
                getData.Province_Code = (string)(cboProvince.EditValue ?? "");
                getData.Province_Name = cboProvince.Text;
                getData.Phone = txtPhone.Text;
                if (HIS.Desktop.Plugins.Library.RegisterConfig.AppConfigs.IsShowLineFirstAddress == 2)
                {
                    getData.Address = this.txtAddress2.Text;
                    getData.Phone = this.txtAddress.Text;
                }
                else
                {
                    getData.Address = this.txtAddress.Text;
                }

                Inventec.Common.Logging.LogSystem.Debug("UCAddressADO: GetValue___" + Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => getData), getData));
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
                getData = null;
            }
            return getData;
        }

        public void RefreshUserControl()
        {
            try
            {
                UCAddressADO dataRefresh = new ADO.UCAddressADO();
                this.lastSetValueData = null;
                ClearDataAddress();
                this.isPatientBHYT = false;
                this.txtPhone.Text = "";
                this.IsPressEnter = false;
                this.currentPatientSDO = null;
                this.ResetRequiredField();
                this.IsValidateAddressCombo(HIS.Desktop.Plugins.Library.RegisterConfig.HisConfigCFG.Validate__T_H_X);
                this.SetDefaultDataToControl(true);
                if (IsChangeStrucAdreess)
                {
                    this.workingCommuneADO = this.workingCommuneADONoDistrict;
                    LoadSourceNoDistrict();
                }
                IsChangeValueMember = false;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        public bool ValidateRequiredField()
        {
            bool valid = true;
            try
            {

                this.positionHandleControl = -1;
                if (!this.dxValidationProviderControl.Validate())
                {
                    IList<Control> invalidControls = this.dxValidationProviderControl.GetInvalidControls();
                    for (int i = invalidControls.Count - 1; i >= 0; i--)
                    {
                        Inventec.Common.Logging.LogSystem.Debug((i == 0 ? "InvalidControls:" : "") + "" + invalidControls[i].Name + ",");
                    }
                    valid = false;
                }

            }
            catch (Exception ex)
            {
                valid = false;
                Inventec.Common.Logging.LogSystem.Error(ex);
            }

            return valid;
        }

    }
}
