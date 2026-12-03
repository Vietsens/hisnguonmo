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
using AutoMapper;
using FlexCel.Report;
using HIS.Desktop.LocalStorage.BackendData;
using Inventec.Common.Adapter;
using Inventec.Common.Logging;
using Inventec.Core;
using MOS.EFMODEL.DataModels;
using MPS.Processor.Mps000062.PDO;
using MPS.ProcessorBase.Core;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace MPS.Processor.Mps000062
{
    public class Mps000062Processor : AbstractProcessor
    {
        internal Mps000062ADOExt mps000062ADOExt = new Mps000062ADOExt();
        internal Mps000062PDO rdo;
        internal List<HIS_SERVICE_REQ> _ServiceReqs { get; set; }
        internal List<HIS_SERVICE_REQ> lstServiceReqs { get; set; }
        internal V_HIS_TRACKING _tracking { get; set; }
        internal List<Mps000062ADO> _Mps000062ADOs { get; set; }
        internal List<Mps000062ExtADO> _Mps000062ExtADOs { get; set; }
        internal List<ServiceCLS> _ServiceCLSs { get; set; } //Dịch vụ không sắp xếp
        internal List<ServiceCLS> _ServiceCLSOrders { get; set; } //Dịch vụ sắp xếp
        internal List<ServiceCLS> _ServiceCLSSplitXNs { get; set; } //Dịch vụ XN được tách theo loại XN
        internal List<ServiceCLS> _ServiceCLSSplits { get; set; }
        internal List<ServiceCLS> _Bloods { get; set; }
        internal List<ServiceCLS> _ExamServices { get; set; }
        internal List<ServiceCLS> _TTServices { get; set; }
        internal List<RemedyCountADO> _RemedyCountADOs { get; set; }
        internal List<ExpMestMetyReqADO> _ExpMestMetyReqADOCommons { get; set; }
        internal List<ExpMestMetyReqADO> _ExpMestMetyReqADOCommonsMix { get; set; } // thuốc pha truyền
        internal List<ExpMestMetyReqADO> _ExpMestMetyReqADOCommons_Merge { get; set; } // thuốc pha truyền và không pha truyền
        internal List<ExpMestMetyReqADO> _ExpMestMetyReqADOCommonsDuTru { get; set; } //thuốc dự trù
        internal List<ExpMestMetyReqADO> _ExpMestMetyReqADOCommonsTHDT { get; set; } //thuốc thực hiện dự trù
        internal List<ServiceCLS> _ServiceClsDuTru { get; set; } //thuốc dự trù cls
        internal List<ServiceCLS> _ServiceClsTHDT { get; set; } //thuốc cls thực hiện dự trù
        internal List<ServiceCLS> _ServiceTtDuTru { get; set; } //thuốc dự trù cls
        internal List<ServiceCLS> _ServiceTtTHDT { get; set; } //thuốc cls thực hiện dự trù
        internal List<ExpMestMetyReqADO> _ExpMestMetyReqADOCommonsDuTru_Merge { get; set; } //thuốc dự trù pha truyền và không pha truyền
        internal List<ExpMestMetyReqADO> _ExpMestMetyReqADOs { get; set; }
        internal List<MedicineLineADO> MedicineLineADOs { get; set; }
        internal List<ExpMestMatyReqADO> _ExpMestMatyReqADOs { get; set; }
        internal List<ExpMestMatyReqADO> _ExpMestMatyReqADOsDuTru { get; set; } // Vật tư dự trù
        internal List<ExpMestMatyReqADO> _ExpMestMatyReqADOsTHDT { get; set; } // Vật tư thực hiện dự trù
        internal List<ServiceReqMetyADO> _ServiceReqMetyADOs { get; set; }
        internal List<ServiceReqMatyADO> _ServiceReqMatyADOs { get; set; }
        internal List<MedicalInstruction> _MedicalInstructions { get; set; }

        //Viec 56831 - duong A: danh sach TUNG DONG IN cua to dieu tri
        internal List<Mps000062PrintRowADO> _PrintRows { get; set; }

        //Viec 56831: bat tinh nang cat khoi bang chinh TEN FILE MAU, vi du "...__SPLIT30.xlsx".
        //Khong doc cau hinh tu backend de tranh cham luong giao dien. Mau nao khong co nhan nay
        //thi khong cat gi ca - cac vien khac giu nguyen hanh vi cu.
        private const string SPLIT_MARK_PATTERN = @"SPLIT(\d{1,3})";
        //Nhan hien o cot Ngay gio cua khoi noi tiep
        private const string CONTINUATION_BLOCK_MARK = "(tiếp)";
        //ID am cap cho khoi noi tiep - khong quan he nao khop nen khoi do khong keo theo thuoc/CLS
        private long continuationBlockId;
        //Doc cau hinh DUNG MOT LAN cho ca lan in. Khong doc lai trong vong lap tung to dieu tri.
        private int maxContentLinePerBlock;
        Dictionary<long, List<NumberDate>> _DicCountNumbers = new Dictionary<long, List<NumberDate>>();
        Dictionary<long, List<NumberDate>> _DicCountNumberByTypes = new Dictionary<long, List<NumberDate>>();
        Dictionary<long, List<NumberDate>> _DicCountNumberByGroup = new Dictionary<long, List<NumberDate>>();//số cả thuốc trong kho và ngoài kho
        Dictionary<long, List<NumberDate>> _DicCountNumberByTypes_InOut = new Dictionary<long, List<NumberDate>>(); //Số theo loại cả thuốc trong kho và ngoài kho
        Dictionary<string, List<NumberDate>> _DicCountNumberActives = new Dictionary<string, List<NumberDate>>(); // đánh số theo hoạt chất

        internal List<ExpMestMetyReqADO> _MediInfusionDutru { get; set; } //thuốc pha truyền dự trù
        internal List<ExpMestMetyReqADO> _MediInfusionTHDT { get; set; } //thuốc pha truyền thực hiện dự trù

        internal List<ExpMestMetyReqADO> _ExpMestMetyReqADOsV2 { get; set; }//Them ghi chu Y lệnh ngày 08/04, 09/04, 10/04

        List<SingleKeyTracking> _SingleKeyTamThans = new List<SingleKeyTracking>();
        SingleKeyTracking keyTamThan { get; set; }

        List<HIS_SERVICE_REQ> ServiceReq;

        List<HIS_EXP_MEST_MEDICINE> _ExpMestMedicinesAll = new List<HIS_EXP_MEST_MEDICINE>();

        internal List<HIS_SERVICE_REQ> _ServiceReqDuTrus { get; set; } // y lệnh dự trù
        /// <summary>
        /// Viec 3352: y lenh DICH VU co the mang gio phut trong USE_TIME (truoc day luon 000000).
        /// Dich vu -> so o muc NGAY de y lenh du tru CUNG NGAY chi dinh van khong bi xep vao nhom du tru,
        /// dung nhu hanh vi truoc khi man Chi dinh dich vu co o gio. Don thuoc giu nguyen phep so cu.
        /// </summary>
        private static bool IsAnticipateByUseTime3352(HIS_SERVICE_REQ req)
        {
            if (req == null || req.USE_TIME == null) return false;
            //Don thuoc va y lenh GIUONG da mang gio phut trong USE_TIME tu truoc viec 3352 -> giu nguyen phep so cu.
            if (req.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__DONDT
                || req.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__DONTT
                || req.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__DONK
                || req.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__DONM
                || req.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__G)
            {
                return req.USE_TIME.Value > req.INTRUCTION_DATE;
            }
            return ((req.USE_TIME.Value / 1000000) * 1000000) > req.INTRUCTION_DATE;
        }

        /// <summary>
        /// Viec 3352: khoa gom nhom khoi du tru theo NGAY du tru. Truoc day gom theo nguyen USE_TIME,
        /// nay y lenh dich vu co gio nen 2 lan du tru cung ngay khac gio se sinh 2 khoi cung tieu de "Du tru ngay dd/MM/yyyy".
        /// </summary>
        private static long? ToUseDateKey3352(long? useTime)
        {
            if (useTime == null) return null;
            return (useTime.Value / 1000000) * 1000000;
        }
        internal List<HIS_SERVICE_REQ> _ServiceReqTHDT { get; set; } // y lệnh thực hiện dự trù

        //TH
        internal List<ImpMestMedicineADO> _ImpMestMedicineADOs { get; set; }
        internal List<ImpMestMaterialADO> _ImpMestMaterialADOs { get; set; }
        internal List<ImpMestBloodADO> _ImpMestBloodADOs { get; set; }

        //suat an
        internal List<SereServRationADO> _SereServRationADO { get; set; }

        List<ExpMestADO> _ExpMestADOs { get; set; }

        internal long _EXECUE_TIME_DHST { get; set; }

        string IS_SHOW = "X";

        long sum_medi_mate = 0;

        public Mps000062Processor(CommonParam param, PrintData printData)
            : base(param, printData)
        {
            rdo = (Mps000062PDO)rdoBase;

            Inventec.Common.Logging.LogSystem.Info("rdo._DicExpMestMedicines: " + Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => rdo._DicExpMestMedicines.Values), rdo._DicExpMestMedicines.Values));
            Inventec.Common.Logging.LogSystem.Info("rdo._DicExpMestMaterials: " + Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => rdo._DicExpMestMaterials.Values), rdo._DicExpMestMaterials.Values));
            Inventec.Common.Logging.LogSystem.Info("rdo._DicServiceReqs: " + Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => rdo._DicServiceReqs.Values), rdo._DicServiceReqs.Values));

        }
        void SetDataExpMestADO()
        {
            try
            {
                _ExpMestADOs = new List<ExpMestADO>();
                if (rdo._DicHisExpMests != null && rdo._DicHisExpMests.Count > 0)
                {
                    foreach (var item in rdo._DicHisExpMests.Values)
                    {
                        HIS_SERVICE_REQ Servicereq = new HIS_SERVICE_REQ();
                        if (rdo._DicServiceReqs != null && rdo._DicServiceReqs.Count > 0)
                        {
                            Servicereq = rdo._DicServiceReqs.Values.FirstOrDefault(o => o.ID == item.SERVICE_REQ_ID);
                        }
                        _ExpMestADOs.Add(new ExpMestADO(item, Servicereq));
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        /// <summary>
        /// ---- STT Ke Thuoc GN HT KS TD Theo loai MEDICINE_GROUP #10061----
        /// </summary>
        void CheckSTTByMedicineGroup()
        {
            try
            {
                if (_ExpMestADOs != null && _ExpMestADOs.Count > 0)
                {
                    _ExpMestMedicinesAll = new List<HIS_EXP_MEST_MEDICINE>();
                    // Sắp xếp theo ngày dùng thuốc thực tế (USE_TIME nếu là đơn dự trù, ngược lại TDL_INTRUCTION_DATE) để khớp với khóa đếm số ngày bên dưới.
                    // Trước đây sắp theo TDL_INTRUCTION_DATE trước → đơn dự trù (chỉ định 23/01, dùng 26/01) bị duyệt trước ngày 24, 25 nên nhận số nhỏ hơn.
                    var ExpMests = _ExpMestADOs.OrderBy(p => p.USE_TIME ?? p.TDL_INTRUCTION_DATE).ThenBy(p => p.TDL_INTRUCTION_DATE).ThenBy(o => o.USE_TIME).ToList();
                    var ExpMestGroups = ExpMests.GroupBy(o => new { o.TDL_INTRUCTION_DATE, o.USE_TIME }).ToList();//group lại theo ngày chỉ định và ngày dự trù
                    int num = 1;
                    foreach (var itemGroups in ExpMestGroups)
                    {
                        List<long> _expMestIds = new List<long>();
                        _expMestIds = itemGroups.Select(p => p.ID).Distinct().ToList();
                        if (rdo._DicExpMestMedicines != null && rdo._DicExpMestMedicines.Count > 0)
                        {
                            List<HIS_EXP_MEST_MEDICINE> _ExpMestMedicines = new List<HIS_EXP_MEST_MEDICINE>();
                            foreach (var item in _expMestIds)
                            {
                                if (rdo._DicExpMestMedicines.ContainsKey(item))
                                {
                                    _ExpMestMedicines.AddRange(rdo._DicExpMestMedicines[item]);
                                }
                            }

                            if (_ExpMestMedicines != null && _ExpMestMedicines.Count > 0)
                            {
                                _ExpMestMedicinesAll.AddRange(_ExpMestMedicines);
                                var expMestGroup = _ExpMestMedicines.Where(o => o.MIXED_INFUSION == null).GroupBy(p => p.TDL_MEDICINE_TYPE_ID).Select(p => p.ToList()).ToList();
                                foreach (var expMedicine in expMestGroup)
                                {
                                    var check = rdo._MedicineTypes.FirstOrDefault(p => p.ID == expMedicine[0].TDL_MEDICINE_TYPE_ID);
                                    if (check == null)
                                    {
                                        continue;
                                    }

                                    #region STT Ke Thuoc GN HT KS TD Theo loai MEDICINE_GROUP #10061
                                    var medicinegroups = HIS.Desktop.LocalStorage.BackendData.BackendDataWorker.Get<HIS_MEDICINE_GROUP>();
                                    var medicinegroup = medicinegroups != null ? medicinegroups.FirstOrDefault(o => o.ID == check.MEDICINE_GROUP_ID) : null;

                                    if (medicinegroup != null && medicinegroup.IS_NUMBERED_TRACKING == 1)
                                    {
                                        if (!_DicCountNumbers.ContainsKey(check.MEDICINE_GROUP_ID ?? 0))
                                        {
                                            NumberDate ado = new NumberDate();
                                            ado.INTRUCTION_DATE = itemGroups.Key.USE_TIME ?? itemGroups.Key.TDL_INTRUCTION_DATE ?? 0;
                                            ado.MEDICINE_TYPE_ID = expMedicine.FirstOrDefault().TDL_MEDICINE_TYPE_ID ?? 0;
                                            ado.MEDICINE_GROUP_ID = check.MEDICINE_GROUP_ID ?? 0;
                                            ado.Num_Order = (short)(medicinegroup != null ? medicinegroup.NUM_ORDER ?? 0 : 0);
                                            ado.num = num;
                                            ado.MIXED_INFUSION = null;
                                            _DicCountNumbers[check.MEDICINE_GROUP_ID ?? 0] = new List<NumberDate>();
                                            _DicCountNumbers[check.MEDICINE_GROUP_ID ?? 0].Add(ado);
                                        }
                                        else
                                        {
                                            NumberDate ado = new NumberDate();
                                            ado.INTRUCTION_DATE = itemGroups.Key.USE_TIME ?? itemGroups.Key.TDL_INTRUCTION_DATE ?? 0;
                                            ado.MEDICINE_TYPE_ID = expMedicine.FirstOrDefault().TDL_MEDICINE_TYPE_ID ?? 0;
                                            ado.MEDICINE_GROUP_ID = check.MEDICINE_GROUP_ID ?? 0;
                                            var _DataNumber = _DicCountNumbers[check.MEDICINE_GROUP_ID ?? 0].FirstOrDefault(p => p.INTRUCTION_DATE == ado.INTRUCTION_DATE);
                                            if (_DataNumber != null)
                                            {
                                                var _DataNumbers = _DicCountNumbers[check.MEDICINE_GROUP_ID ?? 0].Select(p => p.INTRUCTION_DATE).Distinct().ToList();
                                                ado.num = _DataNumbers.Count;
                                            }
                                            else
                                            {
                                                var _DataNumbers = _DicCountNumbers[check.MEDICINE_GROUP_ID ?? 0].Select(p => p.INTRUCTION_DATE).Distinct().ToList();
                                                ado.num = _DataNumbers.Count + 1;
                                            }
                                            ado.Num_Order = (short)(medicinegroup != null ? medicinegroup.NUM_ORDER ?? 0 : 0);
                                            ado.MIXED_INFUSION = null;
                                            _DicCountNumbers[check.MEDICINE_GROUP_ID ?? 0].Add(ado);
                                        }
                                    }
                                    #endregion

                                    #region STT theo loại thuốc cả trong và ngoài kho (việc 47388)
                                    if (!_DicCountNumberByTypes_InOut.ContainsKey(expMedicine.FirstOrDefault().TDL_MEDICINE_TYPE_ID ?? 0))
                                    {
                                        NumberDate ado = new NumberDate();
                                        ado.INTRUCTION_DATE = itemGroups.Key.USE_TIME ?? itemGroups.Key.TDL_INTRUCTION_DATE ?? 0;
                                        ado.MEDICINE_TYPE_ID = expMedicine.FirstOrDefault().TDL_MEDICINE_TYPE_ID ?? 0;
                                        ado.num = num;
                                        ado.MIXED_INFUSION = null;
                                        _DicCountNumberByTypes_InOut[expMedicine.FirstOrDefault().TDL_MEDICINE_TYPE_ID ?? 0] = new List<NumberDate>();
                                        _DicCountNumberByTypes_InOut[expMedicine.FirstOrDefault().TDL_MEDICINE_TYPE_ID ?? 0].Add(ado);
                                    }
                                    else
                                    {
                                        NumberDate ado = new NumberDate();
                                        ado.INTRUCTION_DATE = itemGroups.Key.USE_TIME ?? itemGroups.Key.TDL_INTRUCTION_DATE ?? 0;
                                        ado.MEDICINE_TYPE_ID = expMedicine.FirstOrDefault().TDL_MEDICINE_TYPE_ID ?? 0;

                                        var _DataNumber = _DicCountNumberByTypes_InOut[check.ID].FirstOrDefault(p => p.INTRUCTION_DATE == ado.INTRUCTION_DATE);
                                        if (_DataNumber != null)
                                        {
                                            var _DataNumbers = _DicCountNumberByTypes_InOut[check.ID].Select(p => p.INTRUCTION_DATE).Distinct().ToList();
                                            ado.num = _DataNumbers.Count;
                                        }
                                        else
                                        {
                                            var _DataNumbers = _DicCountNumberByTypes_InOut[check.ID].Select(p => p.INTRUCTION_DATE).Distinct().ToList();
                                            ado.num = _DataNumbers.Count + 1;
                                        }
                                        ado.MIXED_INFUSION = null;

                                        _DicCountNumberByTypes_InOut[expMedicine.FirstOrDefault().TDL_MEDICINE_TYPE_ID ?? 0].Add(ado);
                                    }
                                    #endregion

                                    #region STT Ke Thuoc trong kho và ngoài kho theo checkbox đánh số thứ tự 26055
                                    if (medicinegroup != null && medicinegroup.IS_NUMBERED_TRACKING == 1)
                                    {
                                        if (!_DicCountNumberByGroup.ContainsKey(check.MEDICINE_GROUP_ID ?? 0))
                                        {
                                            NumberDate ado = new NumberDate();
                                            ado.INTRUCTION_DATE = itemGroups.Key.USE_TIME ?? itemGroups.Key.TDL_INTRUCTION_DATE ?? 0;
                                            ado.MEDICINE_TYPE_ID = expMedicine.FirstOrDefault().TDL_MEDICINE_TYPE_ID ?? 0;
                                            ado.MEDICINE_GROUP_ID = check.MEDICINE_GROUP_ID ?? 0;
                                            ado.ACTIVE_INGR_BHYT_CODE = check.ACTIVE_INGR_BHYT_CODE;
                                            ado.ACTIVE_INGR_BHYT_NAME = check.ACTIVE_INGR_BHYT_NAME;
                                            ado.CONCENTRA = check.CONCENTRA;
                                            ado.Num_Order = (short)(medicinegroup != null ? medicinegroup.NUM_ORDER ?? 0 : 0);
                                            ado.num = num;
                                            ado.MIXED_INFUSION = null;
                                            _DicCountNumberByGroup[check.MEDICINE_GROUP_ID ?? 0] = new List<NumberDate>();
                                            _DicCountNumberByGroup[check.MEDICINE_GROUP_ID ?? 0].Add(ado);
                                        }
                                        else
                                        {
                                            NumberDate ado = new NumberDate();
                                            ado.INTRUCTION_DATE = itemGroups.Key.USE_TIME ?? itemGroups.Key.TDL_INTRUCTION_DATE ?? 0;
                                            ado.MEDICINE_TYPE_ID = expMedicine.FirstOrDefault().TDL_MEDICINE_TYPE_ID ?? 0;
                                            ado.MEDICINE_GROUP_ID = check.MEDICINE_GROUP_ID ?? 0;
                                            ado.ACTIVE_INGR_BHYT_CODE = check.ACTIVE_INGR_BHYT_CODE;
                                            ado.ACTIVE_INGR_BHYT_NAME = check.ACTIVE_INGR_BHYT_NAME;
                                            ado.CONCENTRA = check.CONCENTRA;
                                            var _DataNumber = _DicCountNumberByGroup[check.MEDICINE_GROUP_ID ?? 0].FirstOrDefault(p => p.INTRUCTION_DATE == ado.INTRUCTION_DATE);
                                            if (_DataNumber != null)
                                            {
                                                var _DataNumbers = _DicCountNumberByGroup[check.MEDICINE_GROUP_ID ?? 0].Select(p => p.INTRUCTION_DATE).Distinct().ToList();
                                                ado.num = _DataNumbers.Count;
                                            }
                                            else
                                            {
                                                var _DataNumbers = _DicCountNumberByGroup[check.MEDICINE_GROUP_ID ?? 0].Select(p => p.INTRUCTION_DATE).Distinct().ToList();
                                                ado.num = _DataNumbers.Count + 1;
                                            }
                                            ado.Num_Order = (short)(medicinegroup != null ? medicinegroup.NUM_ORDER ?? 0 : 0);
                                            ado.MIXED_INFUSION = null;
                                            _DicCountNumberByGroup[check.MEDICINE_GROUP_ID ?? 0].Add(ado);
                                        }
                                    }
                                    #endregion

                                    #region STT Ke Thuoc GN HT
                                    if (!_DicCountNumberByTypes.ContainsKey(expMedicine.FirstOrDefault().TDL_MEDICINE_TYPE_ID ?? 0))
                                    {
                                        NumberDate ado = new NumberDate();
                                        ado.INTRUCTION_DATE = itemGroups.Key.USE_TIME ?? itemGroups.Key.TDL_INTRUCTION_DATE ?? 0;
                                        ado.MEDICINE_TYPE_ID = expMedicine.FirstOrDefault().TDL_MEDICINE_TYPE_ID ?? 0;
                                        ado.num = num;
                                        ado.MIXED_INFUSION = null;
                                        _DicCountNumberByTypes[expMedicine.FirstOrDefault().TDL_MEDICINE_TYPE_ID ?? 0] = new List<NumberDate>();
                                        _DicCountNumberByTypes[expMedicine.FirstOrDefault().TDL_MEDICINE_TYPE_ID ?? 0].Add(ado);
                                    }
                                    else
                                    {
                                        NumberDate ado = new NumberDate();
                                        ado.INTRUCTION_DATE = itemGroups.Key.USE_TIME ?? itemGroups.Key.TDL_INTRUCTION_DATE ?? 0;
                                        ado.MEDICINE_TYPE_ID = expMedicine.FirstOrDefault().TDL_MEDICINE_TYPE_ID ?? 0;

                                        var _DataNumber = _DicCountNumberByTypes[check.ID].FirstOrDefault(p => p.INTRUCTION_DATE == ado.INTRUCTION_DATE);
                                        if (_DataNumber != null)
                                        {
                                            var _DataNumbers = _DicCountNumberByTypes[check.ID].Select(p => p.INTRUCTION_DATE).Distinct().ToList();
                                            ado.num = _DataNumbers.Count;
                                        }
                                        else
                                        {
                                            var _DataNumbers = _DicCountNumberByTypes[check.ID].Select(p => p.INTRUCTION_DATE).Distinct().ToList();
                                            ado.num = _DataNumbers.Count + 1;
                                        }
                                        ado.MIXED_INFUSION = null;

                                        _DicCountNumberByTypes[expMedicine.FirstOrDefault().TDL_MEDICINE_TYPE_ID ?? 0].Add(ado);
                                    }
                                    #endregion
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        /// <summary>
        /// ---- đánh số thứ tự theo hoạt chất V+ 127097----
        /// </summary>
        void CheckSTTByActive()
        {
            try
            {
                if (_ExpMestADOs != null && _ExpMestADOs.Count > 0)
                {
                    var ExpMests = _ExpMestADOs.OrderBy(p => p.USE_TIME_AND_INTRUCTION_TIME).ToList();
                    var ExpMestGroups = ExpMests.GroupBy(o => o.USE_TIME_AND_INTRUCTION_TIME).ToList();
                    int num = 1;
                    foreach (var itemGroups in ExpMestGroups)
                    {
                        List<long> _expMestIds = new List<long>();
                        _expMestIds = itemGroups.Select(p => p.ID).Distinct().ToList();
                        if (rdo._DicExpMestMedicines != null && rdo._DicExpMestMedicines.Count > 0)
                        {
                            List<ExpMestMedicineADO> _ExpMestMedicineADOs = new List<ExpMestMedicineADO>();
                            foreach (var item in _expMestIds)
                            {
                                if (rdo._DicExpMestMedicines.ContainsKey(item))
                                {
                                    foreach (var itemDic in rdo._DicExpMestMedicines[item])
                                    {
                                        ExpMestMedicineADO Ado = new ExpMestMedicineADO(itemDic, rdo._MedicineTypes);
                                        _ExpMestMedicineADOs.Add(Ado);
                                    }
                                }
                            }

                            if (_ExpMestMedicineADOs != null && _ExpMestMedicineADOs.Count > 0)
                            {
                                var expMestGroup = _ExpMestMedicineADOs.GroupBy(p => p.ACTIVE_INGR_BHYT_CODE).Select(p => p.ToList()).ToList();
                                foreach (var expMedicine in expMestGroup)
                                {
                                    if (String.IsNullOrEmpty(expMedicine[0].ACTIVE_INGR_BHYT_CODE))
                                    {
                                        continue;
                                    }

                                    if (!_DicCountNumberActives.ContainsKey(expMedicine[0].ACTIVE_INGR_BHYT_CODE))
                                    {
                                        NumberDate ado = new NumberDate();
                                        ado.INTRUCTION_DATE = itemGroups.Key ?? 0;
                                        ado.ACTIVE_INGR_BHYT_CODE = expMedicine[0].ACTIVE_INGR_BHYT_CODE;
                                        ado.ACTIVE_INGR_BHYT_NAME = expMedicine[0].ACTIVE_INGR_BHYT_NAME;
                                        ado.num = num;
                                        ado.MIXED_INFUSION = null;
                                        _DicCountNumberActives[expMedicine[0].ACTIVE_INGR_BHYT_CODE] = new List<NumberDate>();
                                        _DicCountNumberActives[expMedicine[0].ACTIVE_INGR_BHYT_CODE].Add(ado);
                                    }
                                    else
                                    {
                                        NumberDate ado = new NumberDate();
                                        ado.INTRUCTION_DATE = itemGroups.Key ?? 0;
                                        ado.ACTIVE_INGR_BHYT_CODE = expMedicine[0].ACTIVE_INGR_BHYT_CODE;
                                        ado.ACTIVE_INGR_BHYT_NAME = expMedicine[0].ACTIVE_INGR_BHYT_NAME;
                                        var _DataNumber = _DicCountNumberActives[expMedicine[0].ACTIVE_INGR_BHYT_CODE].FirstOrDefault(p => p.INTRUCTION_DATE == ado.INTRUCTION_DATE);
                                        if (_DataNumber != null)
                                        {
                                            var _DataNumbers = _DicCountNumberActives[expMedicine[0].ACTIVE_INGR_BHYT_CODE].Select(p => p.INTRUCTION_DATE).Distinct().ToList();
                                            ado.num = _DataNumbers.Count;
                                        }
                                        else
                                        {
                                            var _DataNumbers = _DicCountNumberActives[expMedicine[0].ACTIVE_INGR_BHYT_CODE].Select(p => p.INTRUCTION_DATE).Distinct().ToList();
                                            ado.num = _DataNumbers.Count + 1;
                                        }
                                        ado.MIXED_INFUSION = null;
                                        _DicCountNumberActives[expMedicine[0].ACTIVE_INGR_BHYT_CODE].Add(ado);
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        /// <summary>
        /// ---- STT Ke Thuoc trong kho và ngoài kho theo checkbox đánh số thứ tự 26055----
        /// </summary>
        private void CheckSTTMedicineOutStock()
        {
            try
            {
                if (rdo._DicServiceReqs != null && rdo._DicServiceReqs.Count > 0)
                {
                    // Sắp xếp theo ngày dùng thuốc thực tế (USE_TIME ?? INTRUCTION_DATE) — cùng lý do với CheckSTTByMedicineGroup.
                    var ServiceReqs = rdo._DicServiceReqs.Values.OrderBy(p => p.USE_TIME ?? p.INTRUCTION_DATE).ThenBy(p => p.INTRUCTION_DATE).ThenBy(o => o.USE_TIME).ToList();
                    var ServiceReqGroups = ServiceReqs.GroupBy(o => new { o.INTRUCTION_DATE, o.USE_TIME }).ToList();//group lại theo ngày chỉ định và ngày dự trù
                    int num = 1;
                    foreach (var itemGroups in ServiceReqGroups)
                    {
                        List<long> _ServiceReqIds = new List<long>();
                        _ServiceReqIds = itemGroups.Select(p => p.ID).Distinct().ToList();
                        if (rdo._DicServiceReqMetys != null && rdo._DicServiceReqMetys.Count > 0)
                        {
                            List<HIS_SERVICE_REQ_METY> _ServiceReqMetys = new List<HIS_SERVICE_REQ_METY>();
                            foreach (var item in _ServiceReqIds)
                            {
                                if (rdo._DicServiceReqMetys.ContainsKey(item))
                                {
                                    _ServiceReqMetys.AddRange(rdo._DicServiceReqMetys[item]);
                                }
                            }

                            if (_ServiceReqMetys != null && _ServiceReqMetys.Count > 0)
                            {

                                var ServiceReqMetyGroup = _ServiceReqMetys.GroupBy(p => p.MEDICINE_TYPE_ID).Select(p => p.ToList()).ToList();
                                foreach (var ReqMety in ServiceReqMetyGroup)
                                {
                                    var check = rdo._MedicineTypes.FirstOrDefault(p => p.ID == ReqMety[0].MEDICINE_TYPE_ID);
                                    if (check == null)
                                    {
                                        continue;
                                    }

                                    var medicinegroups = HIS.Desktop.LocalStorage.BackendData.BackendDataWorker.Get<HIS_MEDICINE_GROUP>();
                                    var medicinegroup = medicinegroups != null ? medicinegroups.FirstOrDefault(o => o.ID == check.MEDICINE_GROUP_ID) : null;

                                    if (medicinegroup == null)
                                    {
                                        continue;
                                    }
                                    if (medicinegroup.IS_NUMBERED_TRACKING == 1)
                                    { }
                                    else
                                        continue;

                                    #region STT Ke Thuoc trong kho và ngoài kho theo checkbox đánh số thứ tự 26055
                                    if (!_DicCountNumberByGroup.ContainsKey(check.MEDICINE_GROUP_ID ?? 0))
                                    {
                                        NumberDate ado = new NumberDate();
                                        ado.INTRUCTION_DATE = itemGroups.Key.USE_TIME ?? itemGroups.Key.INTRUCTION_DATE;
                                        ado.MEDICINE_TYPE_ID = ReqMety.FirstOrDefault().MEDICINE_TYPE_ID ?? 0;
                                        ado.MEDICINE_GROUP_ID = check.MEDICINE_GROUP_ID ?? 0;
                                        ado.Num_Order = (short)(medicinegroup != null ? medicinegroup.NUM_ORDER ?? 0 : 0);
                                        ado.ACTIVE_INGR_BHYT_CODE = check.ACTIVE_INGR_BHYT_CODE;
                                        ado.ACTIVE_INGR_BHYT_NAME = check.ACTIVE_INGR_BHYT_NAME;
                                        ado.CONCENTRA = check.CONCENTRA;
                                        ado.num = num;
                                        _DicCountNumberByGroup[check.MEDICINE_GROUP_ID ?? 0] = new List<NumberDate>();
                                        _DicCountNumberByGroup[check.MEDICINE_GROUP_ID ?? 0].Add(ado);
                                    }
                                    else
                                    {
                                        NumberDate ado = new NumberDate();
                                        ado.INTRUCTION_DATE = itemGroups.Key.USE_TIME ?? itemGroups.Key.INTRUCTION_DATE;
                                        ado.MEDICINE_TYPE_ID = ReqMety.FirstOrDefault().MEDICINE_TYPE_ID ?? 0;
                                        ado.MEDICINE_GROUP_ID = check.MEDICINE_GROUP_ID ?? 0;
                                        ado.ACTIVE_INGR_BHYT_CODE = check.ACTIVE_INGR_BHYT_CODE;
                                        ado.ACTIVE_INGR_BHYT_NAME = check.ACTIVE_INGR_BHYT_NAME;
                                        ado.CONCENTRA = check.CONCENTRA;
                                        var _DataNumber = _DicCountNumberByGroup[check.MEDICINE_GROUP_ID ?? 0].FirstOrDefault(p => p.INTRUCTION_DATE == ado.INTRUCTION_DATE);
                                        if (_DataNumber != null)
                                        {
                                            var _DataNumbers = _DicCountNumberByGroup[check.MEDICINE_GROUP_ID ?? 0].Where(p => p.INTRUCTION_DATE == ado.INTRUCTION_DATE).OrderByDescending(p => p.num).FirstOrDefault();
                                            ado.num = _DataNumbers != null ? _DataNumbers.num + 1 : 0;
                                        }
                                        else
                                        {
                                            var _DataNumbers = _DicCountNumberByGroup[check.MEDICINE_GROUP_ID ?? 0].Where(p => p.INTRUCTION_DATE == ado.INTRUCTION_DATE).OrderByDescending(p => p.num).FirstOrDefault();
                                            ado.num = _DataNumbers != null ? _DataNumbers.num + 1 : 0;
                                        }
                                        ado.Num_Order = (short)(medicinegroup != null ? medicinegroup.NUM_ORDER ?? 0 : 0);
                                        _DicCountNumberByGroup[check.MEDICINE_GROUP_ID ?? 0].Add(ado);

                                        var _DataNumberDate = _DicCountNumberByGroup[check.MEDICINE_GROUP_ID ?? 0].Where(p => p.INTRUCTION_DATE > (itemGroups.Key.USE_TIME ?? itemGroups.Key.INTRUCTION_DATE)).OrderBy(o => o.INTRUCTION_DATE).ToList();

                                        if (_DataNumberDate != null && _DataNumberDate.Count() > 0)
                                        {
                                            foreach (var data in _DataNumberDate)
                                            {
                                                data.num += 1;
                                            }
                                        }
                                    }
                                    #endregion

                                    #region STT theo loại thuốc cả trong và ngoài kho (việc 47388)
                                    if (!_DicCountNumberByTypes_InOut.ContainsKey(ReqMety.FirstOrDefault().MEDICINE_TYPE_ID ?? 0))
                                    {
                                        NumberDate ado = new NumberDate();
                                        ado.INTRUCTION_DATE = itemGroups.Key.USE_TIME ?? itemGroups.Key.INTRUCTION_DATE;
                                        ado.MEDICINE_TYPE_ID = ReqMety.FirstOrDefault().MEDICINE_TYPE_ID ?? 0;
                                        ado.ACTIVE_INGR_BHYT_CODE = check.ACTIVE_INGR_BHYT_CODE;
                                        ado.ACTIVE_INGR_BHYT_NAME = check.ACTIVE_INGR_BHYT_NAME;
                                        ado.CONCENTRA = check.CONCENTRA;
                                        ado.num = num;
                                        ado.MIXED_INFUSION = null;
                                        _DicCountNumberByTypes_InOut[ReqMety.FirstOrDefault().MEDICINE_TYPE_ID ?? 0] = new List<NumberDate>();
                                        _DicCountNumberByTypes_InOut[ReqMety.FirstOrDefault().MEDICINE_TYPE_ID ?? 0].Add(ado);
                                    }
                                    else
                                    {
                                        NumberDate ado = new NumberDate();
                                        ado.INTRUCTION_DATE = itemGroups.Key.USE_TIME ?? itemGroups.Key.INTRUCTION_DATE;
                                        ado.MEDICINE_TYPE_ID = ReqMety.FirstOrDefault().MEDICINE_TYPE_ID ?? 0;
                                        ado.ACTIVE_INGR_BHYT_CODE = check.ACTIVE_INGR_BHYT_CODE;
                                        ado.ACTIVE_INGR_BHYT_NAME = check.ACTIVE_INGR_BHYT_NAME;
                                        ado.CONCENTRA = check.CONCENTRA;
                                        var _DataNumber = _DicCountNumberByTypes_InOut[check.ID].FirstOrDefault(p => p.INTRUCTION_DATE == ado.INTRUCTION_DATE);
                                        if (_DataNumber != null)
                                        {
                                            var _DataNumbers = _DicCountNumberByTypes_InOut[check.ID].Select(p => p.INTRUCTION_DATE).Distinct().ToList();
                                            ado.num = _DataNumbers.Count;
                                        }
                                        else
                                        {
                                            var _DataNumbers = _DicCountNumberByTypes_InOut[check.ID].Select(p => p.INTRUCTION_DATE).Distinct().ToList();
                                            ado.num = _DataNumbers.Count + 1;
                                        }
                                        ado.MIXED_INFUSION = null;

                                        _DicCountNumberByTypes_InOut[ReqMety.FirstOrDefault().MEDICINE_TYPE_ID ?? 0].Add(ado);
                                    }
                                    #endregion
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }

        }

        /// <summary>
        /// Hau to toc do truyen cua 1 y lenh. Rong khi y lenh khong nhap (null hoac 0).
        /// </summary>
        private string SpeedSuffix(decimal? speed)
        {
            string result = "";
            try
            {
                if (speed.HasValue && speed.Value > 0)
                {
                    result = " " + speed.Value.ToString("0.##") + " giọt/phút";
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            return result;
        }

        /// <summary>
        /// Noi toc do truyen vao cuoi Huong dan su dung (TUTORIAL) cua tung y lenh thuoc,
        /// ap dung cho ca thuoc linh o kho (HIS_EXP_MEST_MEDICINE) va thuoc tu tuc (HIS_SERVICE_REQ_METY).
        ///
        /// Goi DUY NHAT 1 lan o dau ProcessData, TRUOC moi buoc gom nhom va ghep chuoi:
        ///  - Chi noi 1 lan: cac Dictionary nay la doi tuong dung chung, duoc duyet lai o nhieu
        ///    vong lap (theo tung to dieu tri, nhanh du tru, nhanh thuc hien du tru, nhanh pha truyen).
        ///    Noi ben trong cac vong lap do se ra "... 50 giot/phut 50 giot/phut".
        ///  - Noi TRUOC GroupBy(TDL_MEDICINE_TYPE_ID, TUTORIAL): 2 y lenh cung 1 thuoc, cung huong dan
        ///    su dung nhung KHAC toc do se khong bi gom lam 1 dong va mat toc do cua y lenh sau.
        ///
        /// Nho di o tang du lieu nen ca 32 bien the tag MEDICINES...DATA tren mau in deu co
        /// toc do truyen, khong phai sua mau in to dieu tri.
        /// </summary>
        private void AppendSpeedToTutorial()
        {
            try
            {
                if (rdo._DicExpMestMedicines != null)
                {
                    foreach (var lstMedicine in rdo._DicExpMestMedicines.Values)
                    {
                        if (lstMedicine == null) continue;
                        foreach (var medicine in lstMedicine)
                        {
                            string suffix = SpeedSuffix(medicine.SPEED);
                            if (!String.IsNullOrEmpty(suffix))
                            {
                                medicine.TUTORIAL = (medicine.TUTORIAL ?? "") + suffix;
                            }
                        }
                    }
                }

                if (rdo._DicServiceReqMetys != null)
                {
                    foreach (var lstMety in rdo._DicServiceReqMetys.Values)
                    {
                        if (lstMety == null) continue;
                        foreach (var mety in lstMety)
                        {
                            string suffix = SpeedSuffix(mety.SPEED);
                            if (!String.IsNullOrEmpty(suffix))
                            {
                                mety.TUTORIAL = (mety.TUTORIAL ?? "") + suffix;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        /// <summary>
        /// Gan "Khoa phong moi hoi chan" (HIS_SPECIALIST_EXAM.EXAM_EXECUTE_DEPARMENT_ID, INVITE_TYPE = 2)
        /// vao du lieu in cua to dieu tri tuong ung. Moi hoi chan nhieu khoa thi gop lai, cach nhau dau phay.
        /// </summary>
        private void SetDebateDepartment(Mps000062ADO trackingADO, V_HIS_TRACKING tracking)
        {
            try
            {
                if (trackingADO == null || tracking == null)
                    return;

                if (rdo._SpecialistExams == null || rdo._SpecialistExams.Count <= 0)
                {
                    Inventec.Common.Logging.LogSystem.Debug("Mps000062.SetDebateDepartment: khong co du lieu moi hoi chan (rdo._SpecialistExams rong)");
                    return;
                }

                var invites = rdo._SpecialistExams
                    .Where(o => o != null
                        && (o.IS_DELETE == null || o.IS_DELETE == 0)
                        && o.INVITE_TYPE == 2
                        && (o.TRACKING_ID == tracking.ID || o.EXAM_EXECUTE_TRACKING_ID == tracking.ID))
                    .OrderBy(o => o.INVITE_TIME)
                    .ThenBy(o => o.ID)
                    .ToList();

                if (invites.Count <= 0)
                {
                    Inventec.Common.Logging.LogSystem.Debug(string.Format("Mps000062.SetDebateDepartment: khong tim thay phieu moi hoi chan cho TRACKING_ID = {0}. Tong so phieu = {1}",
                        tracking.ID, rdo._SpecialistExams.Count));
                    return;
                }

                trackingADO.DEBATE_DEPARTMENT_CODE = string.Join(", ", invites
                    .Select(o => o.EXAM_EXECUTE_DEPARTMENT_CODE)
                    .Where(o => !string.IsNullOrWhiteSpace(o))
                    .Distinct());
                trackingADO.DEBATE_DEPARTMENT_NAME = string.Join(", ", invites
                    .Select(o => o.EXAM_EXECUTE_DEPARTMENT_NAME)
                    .Where(o => !string.IsNullOrWhiteSpace(o))
                    .Distinct());
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        /// <summary>
        /// Viec 56831: mot luot theo doi co dien bien benh qua dai lam khoi in cao hon mot trang giay.
        /// Khi do o gop doc cua cot DIEN BIEN (J12:AL38) vat qua moc ngat trang, ma Excel chi ngat duoc
        /// o ranh gioi GIUA HAI DONG BANG, nen no xen ngang dong chu dang nam do.
        ///
        /// Cach xu ly: cat phan dien bien thanh nhieu khoi, moi khoi toi da MAX_CONTENT_LINE_PER_BLOCK dong.
        /// - Khoi dau giu nguyen ID that nen van keo theo thuoc, CLS, cham soc... nhu cu.
        /// - Khoi noi tiep mang ID am. Cac vung lap cua cot Y LENH deu noi voi TrackingADOs qua
        ///   AddRelationship theo ID, khong ban ghi nao khop ID am nen khoi noi tiep chi con chu dien bien.
        /// Khoi nho lai thi vua mot trang, mau in bat lai KeepRows_1_ de khoi khong bao gio bi cat doi.
        /// </summary>
        /// <summary>
        /// Viec 56831: lay so dong toi da moi khoi tu TEN FILE MAU dang in, vi du
        /// "062_To_dieu_tri__SPLIT30.xlsx" -> 30. Khong co nhan -> tra ve 0 = TAT tinh nang.
        /// Doc tu ten file thay vi doc cau hinh backend: khong ton mot lan goi mang nao,
        /// va nhan di kem file mau nen chi vien nao dung mau do moi bat tinh nang.
        /// </summary>
        private int GetMaxContentLinePerBlock()
        {
            try
            {
                if (string.IsNullOrEmpty(this.fileName))
                {
                    Inventec.Common.Logging.LogSystem.Info("Mps000062.SPLIT: khong co duong dan mau -> TAT");
                    return 0;
                }

                //Nhan dat o BAT KY dau trong duong dan: ten file hoac ten thu muc deu duoc
                var match = System.Text.RegularExpressions.Regex.Match(
                    this.fileName, SPLIT_MARK_PATTERN, System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                int value = 0;
                if (match.Success)
                    int.TryParse(match.Groups[1].Value, out value);
                if (value < 0)
                    value = 0;

                Inventec.Common.Logging.LogSystem.Info(string.Format(
                    "Mps000062.SPLIT: so dong moi khoi = {0} ({1}). Mau dang dung: {2}",
                    value, value > 0 ? "BAT" : "TAT - ten mau khong co nhan SPLITnn", this.fileName));

                return value;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
                return 0;
            }
        }

        private void SplitLongContentIntoBlocks(Mps000062ADO firstBlock)
        {
            try
            {
                if (firstBlock == null || string.IsNullOrEmpty(firstBlock.CONTENT))
                    return;

                int maxLine = this.maxContentLinePerBlock;
                if (maxLine <= 0)
                    return;     //Vien khong bat cau hinh -> giu nguyen hanh vi cu

                string[] lines = firstBlock.CONTENT.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
                if (lines.Length <= maxLine)
                    return;

                firstBlock.CONTENT = string.Join("\n", lines.Take(maxLine).ToArray());

                for (int start = maxLine; start < lines.Length; start += maxLine)
                {
                    Mps000062ADO nextBlock = new Mps000062ADO();
                    nextBlock.ID = this.continuationBlockId--;
                    nextBlock.CONTENT = string.Join("\n", lines.Skip(start).Take(maxLine).ToArray());
                    nextBlock.TRACKING_TIME_STR = CONTINUATION_BLOCK_MARK;
                    nextBlock.NUMBER_DAYS_TREATMENT = firstBlock.NUMBER_DAYS_TREATMENT;
                    //Giu cung moc ngay de ham gop o theo ngay (FuncMergeData) xu ly nhu cu
                    nextBlock.TRACKING_DATE_STR = firstBlock.TRACKING_DATE_STR;
                    nextBlock.TRACKING_DATE_SEPARATE_STR = firstBlock.TRACKING_DATE_SEPARATE_STR;
                    _Mps000062ADOs.Add(nextBlock);
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        #region Viec 56831 - duong A: dung tung DONG IN cho to dieu tri

        /// <summary>Mot dong cua cot Y LENH truoc khi ghep voi cot DIEN BIEN</summary>
        private class YLenhLine
        {
            public string Text;
            public string Amount;
            public long Style;
            public YLenhLine(string text, string amount, long style)
            {
                this.Text = text; this.Amount = amount; this.Style = style;
            }
        }

        //Be rong cho phep cua tung cot, tinh theo "don vi chu n" (xem CharWidth) chu khong
        //phai so ky tu - vi chu IN HOA rong gap ruoi chu thuong, dem so ky tu thi dong chu hoa
        //se dai qua o va de sat vao duong ke doc.
        //Do that bang FlexCel tren chinh o gop cua mau (Times New Roman 12), suc chua theo chu 'n':
        //  NGAY GIO   A..I  : 10
        //  DIEN BIEN  J..AL : 34
        //  Y LENH     AM..BO: 39
        //  TEN THUOC  AM..BD: 24
        //Dat thap hon suc chua khoang 6-8% de chu luon dung truoc duong ke, khong cham vach.
        private const int WRAP_DIEN_BIEN = 32;
        private const int WRAP_Y_LENH = 36;
        //Dong IN DAM rong hon dong thuong: o AM..BO chi con chua 35 chu 'n' thay vi 39.
        //Cac dong tieu de (Ngay su dung, Don thuoc du tru, ten nhom dich vu, Thu thuat...)
        //deu in dam nen phai quan hep hon, neu khong van cham vao duong ke doc.
        private const int WRAP_Y_LENH_DAM = 32;
        //Cot Ngay gio A..I hep. Ngay gio va "Ngay dieu tri thu N" deu dai hon nen neu don ca vao
        //mot o thi dong dau moi to dieu tri cao 3-4 hang, con cot Dien Bien chi co mot dong ->
        //tho ra mot khoang trong lon. Rai moi manh ra mot dong rieng de khong con lech.
        //Suc chua that cua o A..I la 10 don vi. Chuoi "14/09/2026" chiem 9,12 don vi nen phai
        //de 10; de 9 thi chuoi ngay bi coi la dai qua o va bi cat cung thanh "14/09/202" + "6".
        private const int WRAP_NGAY_GIO = 10;
        //Dong ten thuoc chia doi: ten o AM..BD, so luong o BE..BO (canh le phai).
        //Viec 56831 (06/11/2026): nang 22 -> 24 = dung suc chua do duoc cua o AM..BD, vi ten dich vu du tru
        //"Dinh luong Anti CCP [Mau]" rong 23,2 don vi bi gay "[Mau]" xuong dong rieng. Giua o ten va o so luong
        //khong co duong ke doc, so luong lai canh le phai nen ten dai toi sat ranh o cung khong cham chu nao.
        private const int WRAP_TEN_THUOC = 24;

        /// <summary>
        /// Ghi chu thu hoi. O so luong BE..BO chi rong 12 don vi nen khong nhet duoc chuoi nay
        /// vao do - in thanh mot dong nghieng rieng o cot chu, giong cach mau cu de o rieng.
        /// </summary>
        private static string BuildThuHoiNote(decimal? thAmount, string unitName)
        {
            decimal th = thAmount ?? 0;
            return th > 0 ? "(Thu hồi " + th + " " + unitName + ")" : "";
        }

        /// <summary>Dong ten thuoc: in dam, so luong tach ra cot rieng canh le phai</summary>
        private static void AddMedicineNameLines(List<YLenhLine> lines, string ten, string amount)
        {
            List<string> parts = ToDisplayLines(ten, WRAP_TEN_THUOC);
            for (int i = 0; i < parts.Count; i++)
                lines.Add(new YLenhLine(parts[i], i == 0 ? amount : "", Mps000062PrintRowADO.STYLE_MEDICINE));
        }

        /// <summary>
        /// Cat mot doan van thanh tung dong vua be rong cot, uu tien ngat o dau cach.
        /// Khong co dau cach (chuoi dai lien tuc) thi cat cung theo be rong.
        /// maxWidth tinh theo "don vi chu n" - xem CharWidth.
        /// </summary>
        private static List<string> WrapText(string text, int maxWidth)
        {
            List<string> result = new List<string>();
            if (text == null) { result.Add(""); return result; }
            if (TextWidth(text) <= maxWidth) { result.Add(text); return result; }

            string rest = text;
            while (TextWidth(rest) > maxWidth)
            {
                int fit = FitLength(rest, maxWidth);
                int cut = rest.LastIndexOf(' ', Math.Min(fit, rest.Length - 1));
                if (cut <= 0) cut = fit;                 //mot tu qua dai: cat cung
                result.Add(rest.Substring(0, cut).TrimEnd());
                rest = rest.Substring(cut).TrimStart();
            }
            if (rest.Length > 0) result.Add(rest);
            if (result.Count == 0) result.Add("");
            return result;
        }

        /// <summary>So ky tu dau tien cua chuoi con nam gon trong be rong cho phep</summary>
        private static int FitLength(string s, double maxWidth)
        {
            double w = 0;
            for (int i = 0; i < s.Length; i++)
            {
                w += CharWidth(s[i]);
                if (w > maxWidth)
                    return i > 0 ? i : 1;
            }
            return s.Length;
        }

        private static double TextWidth(string s)
        {
            double w = 0;
            if (s != null)
                for (int i = 0; i < s.Length; i++)
                    w += CharWidth(s[i]);
            return w;
        }

        //Chu co dau duoc quy ve chu goc de tra be rong. Rieng o/u co rau rong hon o/u thuong
        //nen giu lai thanh chu rieng.
        private const string VN_ACCENTED = "ÀÁÂÃÄÅÈÉÊËÌÍÎÏÒÓÔÕÖÙÚÛÜÝàáâãäåèéêëìíîïòóôõöùúûüýÿĀāĂăĄąĒēĔĕĖėĘęĚěĨĩĪīĬĭĮįİŌōŎŏŐőŨũŪūŬŭŮůŰűŲųŶŷŸƠơƯưǍǎǏǐǑǒǓǔǕǖǗǘǙǚǛǜǞǟǠǡǪǫǬǭǺǻȀȁȂȃȄȅȆȇȈȉȊȋȌȍȎȏȔȕȖȗȦȧȨȩȪȫȬȭȮȯȰȱȲȳḀḁḔḕḖḗḘḙḚḛḜḝḬḭḮḯṌṍṎṏṐṑṒṓṲṳṴṵṶṷṸṹṺṻẎẏẙẠạẢảẤấẦầẨẩẪẫẬậẮắẰằẲẳẴẵẶặẸẹẺẻẼẽẾếỀềỂểỄễỆệỈỉỊịỌọỎỏỐốỒồỔổỖỗỘộỚớỜờỞởỠỡỢợỤụỦủỨứỪừỬửỮữỰựỲỳỴỵỶỷỸỹđĐ";
        private const string VN_BASE     = "AAAAAAEEEEIIIIOOOOOUUUUYaaaaaaeeeeiiiiooooouuuuyyAaAaAaEeEeEeEeEeIiIiIiIiIOoOoOoUuUuUuUuUuUuYyYƠơƯưAaIiOoUuUuUuUuUuAaAaOoOoAaAaAaEeEeIiIiOoOoUuUuAaEeOoOoOoOoYyAaEeEeEeEeEeIiIiOoOoOoOoUuUuUuUuUuYyyAaAaAaAaAaAaAaAaAaAaAaAaEeEeEeEeEeEeEeEeIiIiOoOoOoOoOoOoOoƠơƠơƠơƠơƠơUuUuƯưƯưƯưƯưƯưYyYyYyYydD";

        /// <summary>
        /// Be rong tuong doi cua mot chu, lay chu 'n' lam mot don vi. So do bang FlexCel
        /// tren chinh o gop cua mau (Times New Roman 12): 'i' 0,56 - 'a' 0,89 - 'n' 1,00 -
        /// 'A' 1,48 - 'M' 1,79. Dem theo be rong thay vi dem so ky tu de dong chu IN HOA
        /// khong con dai qua o roi de sat vao duong ke doc.
        /// </summary>
        private static double CharWidth(char c)
        {
            int k = VN_ACCENTED.IndexOf(c);
            char b = k >= 0 ? VN_BASE[k] : c;
            switch (b)
            {
                case ' ': case '.': case ',': return 0.50;
                case '\'': case '!': case '|': case ':': case ';': case '/':
                case 'i': case 'l': case 'j': case 't': return 0.56;
                case '(': case ')': case '[': case ']': case '-': case '"':
                case 'f': case 'r': case 'I': return 0.67;
                case 'J': return 0.78;
                case 's': return 0.79;
                case 'a': case 'c': case 'e': case 'z': case '?': return 0.89;
                case 'ơ': return 1.06;
                case 'ư': return 1.10;
                case 'F': case 'P': case 'S': case '+': case '=': return 1.13;
                case 'Z': return 1.22;
                case 'E': case 'L': case 'T': return 1.26;
                case 'B': case 'C': case 'R': return 1.36;
                case 'w': return 1.44;
                case 'm': case 'Ư': return 1.62;
                case '%': case '@': return 1.67;
                case 'M': return 1.79;
                case 'W': return 1.90;
                default:
                    if (b >= 'A' && b <= 'Z') return 1.48;
                    if (b == 'Ơ') return 1.48;
                    return 1.00;
            }
        }

        /// <summary>Tach theo xuong dong roi quan tiep theo be rong cot: moi dong chu = mot dong bang</summary>
        private static List<string> ToDisplayLines(string text, int maxChars)
        {
            List<string> all = new List<string>();
            string[] parts = (text ?? "").Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
            foreach (string p in parts)
                all.AddRange(WrapText(p, maxChars));
            return all;
        }

        private static void AddLines(List<YLenhLine> lines, string text, string amount, long style)
        {
            if (string.IsNullOrEmpty(text) && string.IsNullOrEmpty(amount))
                return;

            //So luong ghep vao cuoi dong chu thay vi de o cot rieng - de cot Y LENH
            //dung duoc tron be ngang, chu khong bi bo hep lai mot nua.
            string full = text ?? "";
            if (!string.IsNullOrEmpty(amount))
                full = string.IsNullOrEmpty(full) ? amount : full + "   " + amount;

            List<string> parts = ToDisplayLines(full,
                style == Mps000062PrintRowADO.STYLE_BOLD ? WRAP_Y_LENH_DAM : WRAP_Y_LENH);
            for (int i = 0; i < parts.Count; i++)
                lines.Add(new YLenhLine(parts[i], "", style));
        }

        /// <summary>
        /// Gom toan bo cot Y LENH cua MOT to dieu tri thanh danh sach tung dong, dung thu tu
        /// nhu mau in cu dang the hien (xem cac vung lap AM12..AM38 cua mau).
        /// </summary>
        private List<YLenhLine> BuildYLenhLines(Mps000062ADO tracking)
        {
            List<YLenhLine> lines = new List<YLenhLine>();
            long id = tracking.ID;

            //1. Thuoc dieu tri - kem dong tieu de "Ngay su dung"
            var medicines = _ExpMestMetyReqADOCommons != null
                ? _ExpMestMetyReqADOCommons.Where(o => o.TRACKING_ID == id).ToList()
                : new List<ExpMestMetyReqADO>();
            var mediTreatment = medicines.Where(o => o.IS_HOME_PRES != 1).ToList();
            var mediHomePres = medicines.Where(o => o.IS_HOME_PRES == 1).ToList();

            if (medicines.Count > 0)
            {
                string ngaySuDung = Inventec.Common.DateTime.Convert
                    .TimeNumberToDateString(medicines[0].INTRUCTION_TIME_STR.ToString());
                AddLines(lines, "Ngày sử dụng " + ngaySuDung, "", Mps000062PrintRowADO.STYLE_BOLD);
                //Mau goc ke mot net dut ngay duoi dong "Ngay su dung" de tach khoi danh sach thuoc
                lines.Add(new YLenhLine("", "", Mps000062PrintRowADO.STYLE_DATE_LINE));
            }
            AddMedicineLines(lines, mediTreatment, "");
            //Viec 26771: thuoc cap ve tach rieng, co tieu de
            AddMedicineLines(lines, mediHomePres, "Thuốc cấp về:");

            //2. Vat tu
            if (_ExpMestMatyReqADOs != null)
                foreach (var mat in _ExpMestMatyReqADOs.Where(o => o.TRACKING_ID == id))
                    AddMedicineNameLines(lines, mat.MATERIAL_TYPE_NAME,
                        "x " + mat.AMOUNT + " " + mat.SERVICE_UNIT_NAME);

            //2b. Don thuoc / vat tu DU TRU.
            //Viec 56831: KHONG in khoi "thuc hien du tru" nua. Hai khoi nay cung mot don thuoc
            //nen in ca hai thi moi thuoc hien hai lan. Vien chot chi lay khoi du tru.
            //Muon bat lai thi bo chu thich doan duoi.
            AddReserveLines(lines, id, _ServiceReqDuTrus, _ExpMestMetyReqADOCommonsDuTru, _ExpMestMatyReqADOsDuTru,
                "Đơn thuốc dự trù ngày ", "Đơn vật tư dự trù ngày ", true);
            //AddReserveLines(lines, id, _ServiceReqTHDT, _ExpMestMetyReqADOCommonsTHDT, _ExpMestMatyReqADOsTHDT,
            //    "Đơn thuốc thực hiện dự trù ngày ", "Đơn vật tư thực hiện dự trù ngày ", false);

            //2c. Dich vu can lam sang / thu thuat DU TRU - mau cu in ngay duoi khoi thuoc/vat tu du tru
            //(o AM24 ServiceCLSDuTru va AM25 TTServicesDuTru). Truoc day duong A bo sot khoi nay nen
            //y lenh CLS du tru khong len to dieu tri (muc 4 chi lay _ServiceCLSs, da loai y lenh du tru).
            //Cung ly do voi 2b: chi in khoi du tru, khong in khoi "thuc hien du tru".
            AddReserveServiceLines(lines, id);

            //3. Thuoc tu mua
            if (_ServiceReqMetyADOs != null)
                foreach (var m in _ServiceReqMetyADOs.Where(o => o.TRACKING_ID == id))
                    AddLines(lines, "Thuốc tự mua: " + m.MEDICINE_TYPE_NAME,
                        "x " + m.AMOUNT + " " + m.UNIT_NAME, Mps000062PrintRowADO.STYLE_NORMAL);

            //4. Dich vu can lam sang - gom theo loai dich vu nhu mau cu (AM27)
            if (_ServiceCLSs != null)
            {
                string loaiTruoc = null;
                foreach (var cls in _ServiceCLSs.Where(o => o.TRACKING_ID == id))
                {
                    if (!string.IsNullOrEmpty(cls.SERVICE_TYPE_NAME) && cls.SERVICE_TYPE_NAME != loaiTruoc)
                    {
                        AddLines(lines, cls.SERVICE_TYPE_NAME, "", Mps000062PrintRowADO.STYLE_BOLD);
                        loaiTruoc = cls.SERVICE_TYPE_NAME;
                    }
                    AddLines(lines, cls.SERVICE_NAME, "", Mps000062PrintRowADO.STYLE_NORMAL);
                }
            }

            //5. Thu thuat
            if (_TTServices != null)
                foreach (var tt in _TTServices.Where(o => o.TRACKING_ID == id))
                {
                    //Nhan in dam mot dong rieng, noi dung dong duoi - dinh dang ap theo tung dong
                    AddLines(lines, "Thủ thuật:", "", Mps000062PrintRowADO.STYLE_BOLD);
                    AddLines(lines, tt.TDL_SERVICE_NAME
                        + (string.IsNullOrEmpty(tt.INSTRUCTION_NOTE) ? "" : " - " + tt.INSTRUCTION_NOTE),
                        "", Mps000062PrintRowADO.STYLE_NORMAL);
                }

            //6. Y lenh
            AddLines(lines, tracking.MEDICAL_INSTRUCTION, "", Mps000062PrintRowADO.STYLE_NORMAL);

            //7. Cham soc
            AddLines(lines, tracking.CARE_INSTRUCTION, "", Mps000062PrintRowADO.STYLE_NORMAL);

            //8. Mau
            if (_Bloods != null)
                foreach (var b in _Bloods.Where(o => o.TRACKING_ID == id))
                    AddLines(lines, b.TDL_SERVICE_NAME + "   *   " + b.AMOUNT + "  Đơn vị",
                        "", Mps000062PrintRowADO.STYLE_NORMAL);

            //9. Che do an
            if (rdo._Cares != null)
                foreach (var care in rdo._Cares.Where(o => o.TRACKING_ID == id && !string.IsNullOrEmpty(o.NUTRITION)))
                    AddLines(lines, "Chế độ ăn: " + care.NUTRITION, "", Mps000062PrintRowADO.STYLE_NORMAL);

            return lines;
        }

        /// <summary>Do mot danh sach thuoc ra tung dong, kem tieu de nhom neu co</summary>
        private static void AddMedicineLines(List<YLenhLine> lines, List<ExpMestMetyReqADO> medicines, string title)
        {
            if (medicines == null || medicines.Count == 0)
                return;
            if (!string.IsNullOrEmpty(title))
                AddLines(lines, title, "", Mps000062PrintRowADO.STYLE_BOLD);

            foreach (var medi in medicines)
            {
                string stt = (medi.NUMBER_H_N.HasValue && medi.USING_COUNT_NUMBER.HasValue)
                    ? "(" + medi.USING_COUNT_NUMBER + ") " : "";
                string ten = medi.MEDICINE_TYPE_NAME;
                if (!string.IsNullOrEmpty(medi.CONCENTRA))
                    ten += " - " + medi.CONCENTRA;
                AddMedicineNameLines(lines, stt + ten, BuildAmountText(medi));
                AddLines(lines, BuildThuHoiNote(medi.TH_AMOUNT, medi.SERVICE_UNIT_NAME),
                    "", Mps000062PrintRowADO.STYLE_ITALIC);
                //Cach dung thut vao mot nhip cho de doc, thay cho in nghieng
                if (!string.IsNullOrEmpty(medi.TUTORIAL))
                    AddLines(lines, medi.TUTORIAL, "", Mps000062PrintRowADO.STYLE_ITALIC);
            }
        }

        /// <summary>
        /// Don thuoc / vat tu du tru (hoac thuc hien du tru) cua mot to dieu tri.
        /// Mau cu the hien o AM19..AM26: moi phieu co dong tieu de kem ngay, roi den cac dong thuoc/vat tu.
        /// </summary>
        private void AddReserveLines(List<YLenhLine> lines, long trackingId,
            List<HIS_SERVICE_REQ> serviceReqs, List<ExpMestMetyReqADO> medicines,
            List<ExpMestMatyReqADO> materials, string titleMedicine, string titleMaterial, bool isDuTru)
        {
            try
            {
                if (serviceReqs == null || serviceReqs.Count == 0)
                    return;

                var medis = medicines != null
                    ? medicines.Where(o => o.TRACKING_ID == trackingId).ToList() : new List<ExpMestMetyReqADO>();
                var mats = materials != null
                    ? materials.Where(o => o.TRACKING_ID == trackingId).ToList() : new List<ExpMestMatyReqADO>();
                if (medis.Count == 0 && mats.Count == 0)
                    return;

                //Mau cu in mot dong tieu de cho TUNG phieu du tru, kem ngay cua chinh phieu do.
                //Gom theo phieu de nhieu phieu khac ngay khong bi don chung vao mot ngay.
                foreach (var g in medis.GroupBy(o => o.TDL_SERVICE_REQ_ID ?? 0).ToList())
                {
                    AddReserveTitle(lines, serviceReqs, g.Key, titleMedicine);
                    foreach (var medi in g)
                    {
                        //Mau cu: <#NUMBER_BY_TYPE;>--- <ten thuoc>, dau "---" luon co du co so thu tu hay khong
                        string ten = (medi.NUMBER_BY_TYPE.HasValue ? medi.NUMBER_BY_TYPE.ToString() : "")
                            + "--- " + medi.MEDICINE_TYPE_NAME;
                        AddMedicineNameLines(lines, ten, BuildReserveAmountText(medi, isDuTru));
                        AddLines(lines, BuildThuHoiNote(medi.TH_AMOUNT, medi.SERVICE_UNIT_NAME),
                            "", Mps000062PrintRowADO.STYLE_ITALIC);
                        if (!string.IsNullOrEmpty(medi.TUTORIAL))
                            AddLines(lines, medi.TUTORIAL, "", Mps000062PrintRowADO.STYLE_ITALIC);
                    }
                }

                foreach (var g in mats.GroupBy(o => o.TDL_SERVICE_REQ_ID ?? 0).ToList())
                {
                    AddReserveTitle(lines, serviceReqs, g.Key, titleMaterial);
                    foreach (var mat in g)
                        //Mau cu o cot so luong vat tu du tru chi in con so, khong co "x" va khong co don vi
                        AddMedicineNameLines(lines, mat.MATERIAL_TYPE_NAME, mat.AMOUNT.ToString());
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        /// <summary>
        /// Dich vu CLS / thu thuat DU TRU cua mot to dieu tri - tuong ung o ServiceCLSDuTru (AM24) va
        /// TTServicesDuTru (AM25) cua mau cu, va khoi SERVICE_CLS_DuTru___DATA / TT_SERVICE_DuTru___DATA cua mau repx.
        /// Nguon: _ServiceClsDuTru / _ServiceTtDuTru (MedicineDuTruAndThucHien da gan USE_TIME theo y lenh;
        /// _ServiceCLSs va _TTServices da loai cac dong nay nen khong in trung voi muc 4, 5).
        /// Gom theo NGAY du tru (ToUseDateKey3352 - cung khoa voi mau repx) de hai lan du tru cung ngay khac gio
        /// chi sinh mot tieu de "Du tru ngay dd/MM/yyyy"; duoi tieu de la ten loai dich vu in dam roi tung dich vu
        /// kem so luong + don vi tinh the hien NHU DONG THUOC DU TRU (ten in dam, "x 1,0 Lan" o cot canh le phai -
        /// STYLE_MEDICINE) de hai khoi dong bo voi nhau; ghi chu chi dinh (neu co) in nghieng dong duoi nhu cach dung thuoc.
        /// </summary>
        private void AddReserveServiceLines(List<YLenhLine> lines, long trackingId)
        {
            List<ServiceCLS> services = new List<ServiceCLS>();
            if (_ServiceClsDuTru != null)
                services.AddRange(_ServiceClsDuTru.Where(o => o.TRACKING_ID == trackingId && (o.USE_TIME ?? 0) > 0));
            if (_ServiceTtDuTru != null)
                services.AddRange(_ServiceTtDuTru.Where(o => o.TRACKING_ID == trackingId && (o.USE_TIME ?? 0) > 0));
            if (services.Count == 0)
                return;

            //HIS_SERE_SERV chi co TDL_SERVICE_UNIT_ID, khong co ten don vi -> tra bo dem HIS_SERVICE_UNIT
            //(cung cach voi khoi SERVICE_MERGE_X01___DATA cua mau repx). Tra mot lan cho ca khoi.
            List<HIS_SERVICE_UNIT> serviceUnits = null;
            try { serviceUnits = HIS.Desktop.LocalStorage.BackendData.BackendDataWorker.Get<HIS_SERVICE_UNIT>(); }
            catch (Exception ex) { Inventec.Common.Logging.LogSystem.Error(ex); }

            foreach (var byDate in services.OrderBy(o => o.USE_TIME).GroupBy(o => ToUseDateKey3352(o.USE_TIME)))
            {
                AddLines(lines, "Dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(byDate.Key ?? 0),
                    "", Mps000062PrintRowADO.STYLE_BOLD);
                foreach (var byType in byDate.GroupBy(o => o.TDL_SERVICE_TYPE_ID))
                {
                    var serviceType = rdo._ServiceTypes != null ? rdo._ServiceTypes.FirstOrDefault(p => p.ID == byType.Key) : null;
                    AddLines(lines, (serviceType != null ? serviceType.SERVICE_TYPE_NAME : "Không xác định") + ":",
                        "", Mps000062PrintRowADO.STYLE_BOLD);
                    foreach (var service in byType)
                    {
                        string ten = string.IsNullOrEmpty(service.SERVICE_NAME) ? service.TDL_SERVICE_NAME : service.SERVICE_NAME;
                        //Giong dong thuoc du tru: ten in dam, "x <SL> <don vi>" o cot so luong canh le phai
                        AddMedicineNameLines(lines, ten, BuildServiceAmountText(service, serviceUnits));
                        if (!string.IsNullOrEmpty(service.INSTRUCTION_NOTE))
                            AddLines(lines, service.INSTRUCTION_NOTE, "", Mps000062PrintRowADO.STYLE_ITALIC);
                    }
                }
            }
        }

        /// <summary>
        /// Chuoi so luong cua dich vu du tru - cung dinh dang voi thuoc du tru (BuildReserveAmountText):
        /// "x " + so luong + " " + ten don vi tinh, vi du "x 1,0 Lan". Khong tra duoc don vi thi chi in "x so luong".
        /// </summary>
        private static string BuildServiceAmountText(ServiceCLS service, List<HIS_SERVICE_UNIT> serviceUnits)
        {
            try
            {
                string s = "x " + service.AMOUNT;
                var unit = serviceUnits != null ? serviceUnits.FirstOrDefault(o => o.ID == service.TDL_SERVICE_UNIT_ID) : null;
                if (unit != null && !string.IsNullOrEmpty(unit.SERVICE_UNIT_NAME))
                    s += " " + unit.SERVICE_UNIT_NAME;
                return s;
            }
            catch { return ""; }
        }

        /// <summary>
        /// Dong tieu de cua mot phieu du tru. Mau cu bo han dong tieu de khi phieu khong co
        /// ngay su dung: <#if(<#ServiceReqDuTru.USE_TIME;> = 0;;Don thuoc du tru ngay ...)>
        /// </summary>
        private static void AddReserveTitle(List<YLenhLine> lines, List<HIS_SERVICE_REQ> serviceReqs,
            long serviceReqId, string title)
        {
            var req = serviceReqs.FirstOrDefault(o => o.ID == serviceReqId);
            if (req == null || (req.USE_TIME ?? 0) <= 0)
                return;
            AddLines(lines, title + Inventec.Common.DateTime.Convert.TimeNumberToDateString(req.USE_TIME.ToString()),
                "", Mps000062PrintRowADO.STYLE_BOLD);
        }

        /// <summary>
        /// So luong dong thuoc du tru / thuc hien du tru, lay dung o ma mau cu doc:
        ///   du tru        : x <#MedicinesDuTru.AMOUNTDuTru;> <#SERVICE_UNIT_NAME;>
        ///   thuc hien DT  : x <#MedicinesTHDT.AMOUNT;> <#SERVICE_UNIT_NAME;>
        /// Truoc day ham nay doc AMOUNTTHDT cho nhanh thuc hien du tru nen in ra "x 0".
        /// </summary>
        private static string BuildReserveAmountText(ExpMestMetyReqADO medi, bool isDuTru)
        {
            try
            {
                decimal sl = isDuTru ? medi.AMOUNTDuTru : medi.AMOUNT;
                decimal th = medi.TH_AMOUNT ?? 0;
                //Khong thu hoi gi ma so luong van ra 0 la do chua gom duoc theo phieu -> lay tong cua dong thuoc
                if (sl == 0 && th == 0)
                    sl = medi.AMOUNT;
                if (sl - th == 0)
                    return "Đã thu hồi";
                string s = "x " + sl + " " + medi.SERVICE_UNIT_NAME;
                return s;
            }
            catch { return ""; }
        }

        /// <summary>Viec 56831 - duong A: dung dong in cho TAT CA to dieu tri, goi sau khi du lieu da day du</summary>
        private void BuildAllPrintRows()
        {
            try
            {
                if (_PrintRows == null)
                    _PrintRows = new List<Mps000062PrintRowADO>();
                _PrintRows.Clear();

                if (_Mps000062ADOs == null)
                    return;

                //Bo qua cac khoi noi tiep cua duong B (ID am) - duong A khong can cat khoi
                var trackings = _Mps000062ADOs.Where(o => o.ID > 0).ToList();
                for (int i = 0; i < trackings.Count; i++)
                {
                    BuildPrintRows(trackings[i]);

                    //Cuoi moi to dieu tri: mot dong danh cho chu ky (co san key ky tu dong),
                    //roi moi den dong ke ngang dong khung. Chu ky nam trong bang giong mau vien gui.
                    _PrintRows.Add(new Mps000062PrintRowADO
                    {
                        TRACKING_ID = trackings[i].ID,
                        NUM_ORDER = 0,
                        NGAY_GIO = "",
                        NGAY_DIEU_TRI = "",
                        DIEN_BIEN = "",
                        Y_LENH = "",
                        Y_LENH_SL = "",
                        STYLE = Mps000062PrintRowADO.STYLE_SIGN
                    });

                    //Trong khoi khong con ke ngang de nhin lien mach nhu o gop cu.
                    //Ket thuc moi to dieu tri phat mot dong ke ngang de phan cach, giong mau cu.
                    _PrintRows.Add(new Mps000062PrintRowADO
                    {
                        TRACKING_ID = trackings[i].ID,
                        NUM_ORDER = 0,
                        NGAY_GIO = "",
                        NGAY_DIEU_TRI = "",
                        DIEN_BIEN = "",
                        Y_LENH = "",
                        Y_LENH_SL = "",
                        STYLE = Mps000062PrintRowADO.STYLE_END_LINE
                    });
                }

                Inventec.Common.Logging.LogSystem.Info(string.Format(
                    "Mps000062.PrintRows: da dung {0} dong in cho {1} to dieu tri",
                    _PrintRows.Count, _Mps000062ADOs.Count(o => o.ID > 0)));
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private static string BuildAmountText(ExpMestMetyReqADO medi)
        {
            try
            {
                decimal th = medi.TH_AMOUNT ?? 0;
                if (medi.AMOUNT - th == 0)
                    return "Đã thu hồi";
                string s = "x " + medi.AMOUNT + " " + medi.SERVICE_UNIT_NAME;
                return s;
            }
            catch { return ""; }
        }

        /// <summary>
        /// Ghep cot DIEN BIEN va cot Y LENH thanh tung dong in. So dong = ben nao dai hon.
        /// Dong dau mang Ngay gio; cac dong sau de trong o do.
        /// </summary>
        private void BuildPrintRows(Mps000062ADO tracking)
        {
            try
            {
                if (tracking == null)
                    return;

                List<string> dienBien = string.IsNullOrEmpty(tracking.CONTENT)
                    ? new List<string>()
                    : ToDisplayLines(tracking.CONTENT, WRAP_DIEN_BIEN);

                List<YLenhLine> yLenh = BuildYLenhLines(tracking);

                //Ngay gio + ngay dieu tri thu may: moi manh mot dong rieng.
                //Tach san ngay va gio ra hai dong. De lien "14/09/2026 21:52" thi cho ngat duy nhat
                //la dau cach o giua, nam ngoai be rong cot, nen chuoi bi cat cung giua con so.
                string ngayGioStr = (tracking.TRACKING_TIME_STR ?? "").Trim();
                int viTriCach = ngayGioStr.IndexOf(' ');
                if (viTriCach > 0)
                    ngayGioStr = ngayGioStr.Substring(0, viTriCach) + "\n" + ngayGioStr.Substring(viTriCach + 1).Trim();
                List<string> ngayGio = ToDisplayLines(ngayGioStr, WRAP_NGAY_GIO);
                //Cac dong tu day tro di la "Ngay dieu tri thu: N" - mau in dam rieng phan nay
                int dongDamTuDay = ngayGio.Count;
                ngayGio.AddRange(ToDisplayLines(
                    "Ngày điều trị thứ: " + tracking.NUMBER_DAYS_TREATMENT, WRAP_NGAY_GIO));

                //Ghep ba cot lai. Rieng dong net dut chi cao 2,3pt nen khong duoc mang chu:
                //no khong an mot dong cua cot Ngay gio hay Dien bien, hai cot do lui xuong dong sau.
                int iNgay = 0, iDien = 0, iY = 0, stt = 0;
                while (iNgay < ngayGio.Count || iDien < dienBien.Count || iY < yLenh.Count)
                {
                    bool laNetDut = iY < yLenh.Count
                        && yLenh[iY].Style == Mps000062PrintRowADO.STYLE_DATE_LINE;

                    Mps000062PrintRowADO row = new Mps000062PrintRowADO();
                    row.TRACKING_ID = tracking.ID;
                    row.NUM_ORDER = ++stt;
                    bool damNgayGio = false;
                    if (!laNetDut && iNgay < ngayGio.Count)
                    {
                        damNgayGio = iNgay >= dongDamTuDay;
                        row.NGAY_GIO = ngayGio[iNgay++];
                    }
                    else row.NGAY_GIO = "";
                    row.NGAY_DIEU_TRI = "";     //da gop vao NGAY_GIO, moi manh mot dong
                    row.DIEN_BIEN = (!laNetDut && iDien < dienBien.Count) ? dienBien[iDien++] : "";
                    row.Y_LENH = (iY < yLenh.Count) ? yLenh[iY].Text : "";
                    row.Y_LENH_SL = (iY < yLenh.Count) ? yLenh[iY].Amount : "";
                    row.STYLE = (iY < yLenh.Count) ? yLenh[iY].Style : Mps000062PrintRowADO.STYLE_NORMAL;
                    if (damNgayGio)
                        row.STYLE += Mps000062PrintRowADO.STYLE_NGAY_GIO_DAM;
                    if (iY < yLenh.Count) iY++;
                    _PrintRows.Add(row);
                }
                if (stt == 0)
                {
                    //To dieu tri rong: van in mot dong de giu khung bang
                    Mps000062PrintRowADO row = new Mps000062PrintRowADO();
                    row.TRACKING_ID = tracking.ID;
                    row.NUM_ORDER = 1;
                    row.NGAY_GIO = ""; row.NGAY_DIEU_TRI = ""; row.DIEN_BIEN = "";
                    row.Y_LENH = ""; row.Y_LENH_SL = "";
                    row.STYLE = Mps000062PrintRowADO.STYLE_NORMAL;
                    _PrintRows.Add(row);
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        #endregion

        private void ProcessorDataPrint()
        {
            try
            {
                _ExpMestMetyReqADOCommons = new List<ExpMestMetyReqADO>();
                _ExpMestMetyReqADOCommonsMix = new List<ExpMestMetyReqADO>();
                _Mps000062ADOs = new List<Mps000062ADO>();
                continuationBlockId = -1;                                   //Viec 56831
                _PrintRows = new List<Mps000062PrintRowADO>();              //Viec 56831 - duong A
                maxContentLinePerBlock = GetMaxContentLinePerBlock();       //Viec 56831: doc cau hinh 1 lan duy nhat
                _Mps000062ExtADOs = new List<Mps000062ExtADO>();
                _ExpMestMetyReqADOs = new List<ExpMestMetyReqADO>();
                _ServiceCLSs = new List<ServiceCLS>();
                _ServiceCLSSplits = new List<ServiceCLS>();
                _ServiceCLSOrders = new List<ServiceCLS>();
                _ServiceCLSSplitXNs = new List<ServiceCLS>();
                _Bloods = new List<ServiceCLS>();
                _ExamServices = new List<ServiceCLS>();
                _TTServices = new List<ServiceCLS>();
                _RemedyCountADOs = new List<RemedyCountADO>();
                _ExpMestMatyReqADOs = new List<ExpMestMatyReqADO>();
                _ServiceReqMetyADOs = new List<ServiceReqMetyADO>();
                _ServiceReqMatyADOs = new List<ServiceReqMatyADO>();
                _ImpMestMedicineADOs = new List<ImpMestMedicineADO>();
                _ImpMestMaterialADOs = new List<ImpMestMaterialADO>();
                _ImpMestBloodADOs = new List<ImpMestBloodADO>();
                _MedicalInstructions = new List<MedicalInstruction>();

                _ExpMestMetyReqADOsV2 = new List<ExpMestMetyReqADO>();
                _SereServRationADO = new List<SereServRationADO>();

                lstServiceReqs = new List<HIS_SERVICE_REQ>();

                ServiceReq = new List<HIS_SERVICE_REQ>();
                _ServiceReqDuTrus = new List<HIS_SERVICE_REQ>();
                _ServiceReqTHDT = new List<HIS_SERVICE_REQ>();

                _ExpMestMetyReqADOCommons_Merge = new List<ExpMestMetyReqADO>();
                _ExpMestMetyReqADOCommonsDuTru_Merge = new List<ExpMestMetyReqADO>();

                if (rdo._Trackings != null && rdo._Trackings.Count > 0)
                {
                    foreach (var itemTracking in rdo._Trackings)
                    {
                        this.IS_SHOW = "X";
                        this.sum_medi_mate = 0;
                        _tracking = new V_HIS_TRACKING();
                        _tracking = itemTracking;
                        keyTamThan = new SingleKeyTracking();

                        #region Thông tin chẩn đoán tờ điều trị
                        string icd_Name = "", icd_text = "";
                        //Review
                        if (!string.IsNullOrEmpty(itemTracking.ICD_CODE))
                        {
                            var icd = rdo._Icds.Where(p => p.ICD_CODE == itemTracking.ICD_CODE).FirstOrDefault();
                            if (icd != null)
                            {
                                if (!string.IsNullOrEmpty(itemTracking.ICD_NAME) && icd.ICD_NAME.Trim() != itemTracking.ICD_NAME.Trim())
                                {
                                    icd_Name = itemTracking.ICD_NAME;
                                }
                                else
                                    icd_Name = icd.ICD_NAME;
                            }
                        }

                        icd_text = itemTracking.ICD_TEXT;


                        #endregion

                        #region TrackingTime
                        Mps000062ADO _service = new Mps000062ADO();

                        Mapper.CreateMap<V_HIS_TRACKING, Mps000062ADO>();
                        _service = Mapper.Map<V_HIS_TRACKING, Mps000062ADO>(itemTracking);
                        _service.TRACKING_TIME_STR = Inventec.Common.DateTime.Convert.TimeNumberToTimeStringWithoutSecond(itemTracking.TRACKING_TIME);
                        var CheckTrackingTime = Inventec.Common.DateTime.Convert.TimeNumberToSystemDateTime(itemTracking.TRACKING_TIME);
                        _service.IS_T7_OR_CN = (CheckTrackingTime.Value.DayOfWeek == DayOfWeek.Sunday || CheckTrackingTime.Value.DayOfWeek == DayOfWeek.Saturday) ? "X" : "";
                        _service.TRACKING_DATE_STR = Inventec.Common.DateTime.Convert.TimeNumberToDateString(itemTracking.TRACKING_TIME);
                        _service.TRACKING_DATE_SEPARATE_STR = Inventec.Common.DateTime.Convert.TimeNumberToDateStringSeparateString(itemTracking.TRACKING_TIME);
                        var User = BackendDataWorker.Get<ACS.EFMODEL.DataModels.ACS_USER>().FirstOrDefault(o => o.LOGINNAME == itemTracking.CREATOR);

                        _service.TRACKING_USERNAME = User != null ? User.USERNAME : "";

                        #region Khoa hoi chan
                        SetDebateDepartment(_service, itemTracking);
                        #endregion

                        keyTamThan.TRACKING_DATE_STR = Inventec.Common.DateTime.Convert.TimeNumberToDateString(itemTracking.TRACKING_TIME);
                        if (!string.IsNullOrEmpty(itemTracking.MEDICAL_INSTRUCTION) && itemTracking.MEDICAL_INSTRUCTION.Length > 100)
                        {
                            var str = itemTracking.MEDICAL_INSTRUCTION.Split('\n');
                            foreach (var item in str)
                            {
                                if (!string.IsNullOrEmpty(item))
                                {
                                    MedicalInstruction _Medical = new MedicalInstruction();
                                    _Medical.TRACKING_ID = _tracking.ID;
                                    _Medical.MEDICAL_INSTRUCTION += item;// +". ";

                                    _MedicalInstructions.Add(_Medical);
                                }
                            }
                        }
                        else
                        {
                            MedicalInstruction _Medical = new MedicalInstruction();
                            _Medical.TRACKING_ID = itemTracking.ID;
                            _Medical.MEDICAL_INSTRUCTION = itemTracking.MEDICAL_INSTRUCTION;
                            _MedicalInstructions.Add(_Medical);
                        }

                        if (rdo._Dhsts != null && rdo._Dhsts.Count > 0)
                        {
                            var dhst = rdo._Dhsts.OrderByDescending(o => o.MODIFY_TIME).FirstOrDefault(o => o.TRACKING_ID == itemTracking.ID);

                            if (dhst != null)
                            {
                                _service.BELLY = dhst.BELLY;
                                _service.BLOOD_PRESSURE_MAX = dhst.BLOOD_PRESSURE_MAX;
                                _service.BLOOD_PRESSURE_MIN = dhst.BLOOD_PRESSURE_MIN;
                                _service.BREATH_RATE = dhst.BREATH_RATE;
                                _service.CHEST = dhst.CHEST;
                                _service.HEIGHT = dhst.HEIGHT;
                                _service.PULSE = dhst.PULSE;
                                _service.TEMPERATURE = dhst.TEMPERATURE;
                                _service.VIR_BMI = dhst.VIR_BMI;
                                _service.VIR_BODY_SURFACE_AREA = dhst.VIR_BODY_SURFACE_AREA;
                                _service.WEIGHT = dhst.WEIGHT;
                                _service.CAPILLARY_BLOOD_GLUCOSE = dhst.CAPILLARY_BLOOD_GLUCOSE;
                                _service.SPO2 = dhst.SPO2;
                                _service.O2 = dhst.O2;
                                _service.FIO2 = dhst.FIO2;
                                _service.GCS = dhst.GCS;
                                _service.LOC = dhst.LOC;
                                _service.AVPU = dhst.AVPU;
                                _service.LOC_NAME = DhstNameUtil.GetLocName(dhst.LOC);
                                _service.AVPU_NAME = DhstNameUtil.GetAvpuName(dhst.AVPU);
                                _service.NOTE = dhst.NOTE;
                                if (rdo._Trackings != null && rdo._Trackings.Count == 1 && dhst.EXECUTE_TIME != null)
                                {
                                    this._EXECUE_TIME_DHST = dhst.EXECUTE_TIME ?? 0;
                                }
                            }
                        }
                        #endregion

                        #region ServiceReqIds
                        _ServiceReqs = new List<HIS_SERVICE_REQ>();

                        if (rdo._DicServiceReqs != null)
                        {
                            ServiceReq = rdo._DicServiceReqs.Values.Distinct().ToList();
                            var ser = rdo._DicServiceReqs.Values.Where(p => p.TRACKING_ID == itemTracking.ID || p.USED_FOR_TRACKING_ID == itemTracking.ID).ToList();
                            if (ser != null && ser.Count > 0)
                            {
                                _ServiceReqs = ser.ToList();
                                lstServiceReqs.AddRange(ser.ToList());
                            }

                            var serDuTru = rdo._DicServiceReqs.Values.Where(p => p.TRACKING_ID == itemTracking.ID && IsAnticipateByUseTime3352(p) && (p.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__DONDT || p.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__DONTT || p.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__XN
                                        || p.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__CDHA
                                        || p.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__TT
                                        || p.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__TDCN
                                        || p.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__G
                                        || p.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__NS
                                        || p.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__SA
                                        || p.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__PT
                                        || p.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__GPBL)).ToList();
                            if (serDuTru != null && serDuTru.Count > 0)
                            {
                                _ServiceReqDuTrus.AddRange(serDuTru);
                                _ServiceReqDuTrus = _ServiceReqDuTrus.OrderBy(o => o.INTRUCTION_TIME).ThenBy(p => p.USE_TIME).ThenBy(n => n.ID).ToList();
                            }

                            var serTHDT = rdo._DicServiceReqs.Values.Where(p => p.USED_FOR_TRACKING_ID == itemTracking.ID && IsAnticipateByUseTime3352(p) && (p.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__DONDT || p.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__DONTT || p.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__XN
                                        || p.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__CDHA
                                        || p.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__TT
                                        || p.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__TDCN
                                        || p.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__G
                                        || p.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__NS
                                        || p.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__SA
                                        || p.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__PT
                                        || p.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__GPBL)).ToList();
                            if (serTHDT != null && serTHDT.Count > 0)
                            {
                                _ServiceReqTHDT.AddRange(serTHDT);
                                _ServiceReqTHDT = _ServiceReqTHDT.OrderBy(o => o.INTRUCTION_TIME).ThenBy(p => p.USE_TIME).ThenBy(n => n.ID).ToList();
                            }
                        }
                        else
                        {
                            return;
                        }
                        lstServiceReqs.Distinct().ToList();
                        Inventec.Common.Logging.LogSystem.Warn("ServiceReqIds: " + itemTracking.ID);
                        Inventec.Common.Logging.LogSystem.Info("ProcessorDataPrint: " + Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => _ServiceReqTHDT), _ServiceReqTHDT));
                        #endregion

                        CreateThread();

                        MediMateTH();

                        #region --- Tam Than ---
                        var rsCare = rdo._Cares.FirstOrDefault(p => p.TRACKING_ID == itemTracking.ID);
                        string care = "";
                        if (rsCare != null)
                        {
                            care = rsCare.NUTRITION;
                        }
                        var rsCareDetail = rdo._CareDetails.Where(p => p.TRACKING_ID == itemTracking.ID).ToList();
                        if (rsCareDetail != null && rsCareDetail.Count > 0)
                        {
                            foreach (var itemCareDetail in rsCareDetail)
                            {
                                if (care == "")
                                    keyTamThan.Y_LENH += " - " + itemCareDetail.CARE_TYPE_NAME + "\r\n";
                                else
                                    keyTamThan.Y_LENH += " - " + care + "/ " + itemCareDetail.CARE_TYPE_NAME + "\r\n";
                            }
                        }
                        #endregion

                        _SingleKeyTamThans.Add(keyTamThan);
                        _service.ICD_NAME_TRACKING = icd_Name;
                        _service.IS_SHOW_MEDICINE = this.IS_SHOW;
                        _service.SUM_MEDI_MATE = this.sum_medi_mate;
                        _service.ICD_TEXT_TRACKING = icd_text;

                        if (itemTracking.TRACKING_TIME != null && rdo._Treatment != null && rdo._Treatment.CLINICAL_IN_TIME != null)
                        {
                            System.DateTime TrackingTime = System.DateTime.ParseExact(itemTracking.TRACKING_TIME.ToString(), "yyyyMMddHHmmss",
                                         System.Globalization.CultureInfo.InvariantCulture);
                            System.DateTime ClinicalInTime = System.DateTime.ParseExact(rdo._Treatment.CLINICAL_IN_TIME.ToString(), "yyyyMMddHHmmss",
                                         System.Globalization.CultureInfo.InvariantCulture);

                            _service.NUMBER_DAYS_TREATMENT = (long)((TimeSpan)(TrackingTime.Date - ClinicalInTime.Date)).TotalDays + 1;
                        }

                        //Viec 26771: tieu de khoi thuoc cap ve, chi set khi to dieu tri co thuoc mang ve
                        _service.HOME_PRES_TITLE = (_ExpMestMetyReqADOs != null && _ExpMestMetyReqADOs.Exists(o => o.TRACKING_ID == itemTracking.ID && o.IS_HOME_PRES == 1)) ? "Thuốc cấp về:" : "";

                        _Mps000062ADOs.Add(_service);

                        this.ProcessMedicineLine();

                        //Viec 56831: cat nho phan dien bien de mot khoi in khong cao qua mot trang giay
                        SplitLongContentIntoBlocks(_service);
                    }
                }

                if (rdo._SereServRations != null && rdo._SereServRations.Count > 0)
                {
                    var Ration = rdo._SereServRations.GroupBy(o => o.TRACKING_ID).Select(p => p.ToList()).ToList();

                    foreach (var itemRation in Ration)
                    {
                        List<string> RationInfos = new List<string>();
                        SereServRationADO ado = new SereServRationADO(itemRation[0]);
                        foreach (var item in itemRation)
                        {
                            RationInfos.Add(item.RATION_TIME_NAME + " : " + item.SERVICE_CODE);
                        }

                        if (RationInfos != null && RationInfos.Count > 0)
                        {
                            ado.RATION_INFO = String.Join("; ", RationInfos);
                        }

                        _SereServRationADO.Add(ado);
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void CreateThread()
        {
            Thread threadMedicines = new Thread(Medicines);
            Thread threadMaterials = new Thread(Materials);
            Thread threadServices = new Thread(Services);
            Thread threadServicesOrder = new Thread(ServiceOrders);
            // Thread threadServiceReqMetys = new Thread(ServiceReqMetys);
            //  Thread threadServiceReqMatys = new Thread(ServiceReqMatys);
            Thread threadBloos = new Thread(Bloods);

            try
            {
                threadMedicines.Start();
                threadMaterials.Start();
                threadServices.Start();
                threadServicesOrder.Start();
                //threadServiceReqMetys.Start();
                // threadServiceReqMatys.Start();
                threadBloos.Start();

                threadMedicines.Join();
                threadMaterials.Join();
                threadServices.Join();
                threadServicesOrder.Join();
                // threadServiceReqMetys.Join();
                // threadServiceReqMatys.Join();
                threadBloos.Join();
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
                threadMedicines.Abort();
                threadMaterials.Abort();
                threadServices.Abort();
                threadServicesOrder.Abort();
                // threadServiceReqMetys.Abort();
                //threadServiceReqMatys.Abort();
                threadBloos.Abort();
            }
        }

        private void Medicines()
        {
            try
            {
                //Gan mac dinh thang
                RemedyCountADO remedyCountAddNull = new RemedyCountADO();
                remedyCountAddNull.TRACKING_ID = _tracking.ID;
                remedyCountAddNull.EXP_MEST_ID = 0;
                remedyCountAddNull.REMEDY_COUNT = 0;
                _RemedyCountADOs.Add(remedyCountAddNull);
                if (_ServiceReqs != null && _ServiceReqs.Count > 0)
                {
                    List<ExpMestMetyReqADO> __ExpMestMetyReqADO_V2s = new List<ExpMestMetyReqADO>();
                    //1.Lay tu danh sach yeu cau
                    foreach (var itemByServiceReq in _ServiceReqs)
                    {
                        var iiiiintruc = itemByServiceReq.INTRUCTION_DATE;
                        if (itemByServiceReq.IS_NOT_SHOW_MEDICINE_TRACKING == 1)
                            continue;
                        long SerId = itemByServiceReq.ID;
                        var itemServiceReq = rdo._DicServiceReqs.ContainsKey(SerId) ? rdo._DicServiceReqs[SerId] : null;
                        var itemExpMest = rdo._DicHisExpMests.ContainsKey(SerId) ? rdo._DicHisExpMests[SerId] : null;
                        if (itemServiceReq == null || itemExpMest == null)
                            continue;

                        List<HIS_EXP_MEST_MEDICINE> _expMestMedicines = new List<HIS_EXP_MEST_MEDICINE>();
                        if (rdo._DicExpMestMedicines.ContainsKey(itemExpMest.ID))
                        {
                            _expMestMedicines = rdo._DicExpMestMedicines[itemExpMest.ID].ToList();
                        }
                        if (_expMestMedicines != null && _expMestMedicines.Count > 0)
                        {
                            _expMestMedicines = _expMestMedicines.OrderBy(p => p.NUM_ORDER).ToList();
                        }
                        else
                            continue;
                        if (rdo._WorkPlaceSDO != null && !rdo._WorkPlaceSDO.IsShowMedicineLine)
                        {
                            RemedyCountADO remedyCount = new RemedyCountADO();
                            remedyCount.TRACKING_ID = _tracking.ID;
                            remedyCount.EXP_MEST_ID = itemExpMest.ID;//EXP_MEST_ID
                            remedyCount.REMEDY_COUNT = itemServiceReq.REMEDY_COUNT;
                            remedyCount.PRESCRIPTION_TYPE_ID = itemServiceReq.PRESCRIPTION_TYPE_ID ?? 0;
                            var tutorial = _expMestMedicines.FirstOrDefault(o => !String.IsNullOrWhiteSpace(o.TUTORIAL) && itemExpMest.ID == o.EXP_MEST_ID);
                            remedyCount.TUTORIAL_REMEDY = tutorial != null ? tutorial.TUTORIAL : "";


                            long userTimeTo = _expMestMedicines.Max(p => p.USE_TIME_TO ?? 0);
                            long intructionTime = itemServiceReq.INTRUCTION_TIME;
                            if (userTimeTo > 0 && intructionTime > 0)
                            {
                                DateTime dtIntructionTime = System.DateTime.ParseExact(intructionTime.ToString(), "yyyyMMddHHmmss",
                                      System.Globalization.CultureInfo.InvariantCulture);
                                DateTime dtUserTimeTo = System.DateTime.ParseExact(userTimeTo.ToString(), "yyyyMMddHHmmss",
                                                       System.Globalization.CultureInfo.InvariantCulture);
                                TimeSpan ts = new TimeSpan();
                                ts = (TimeSpan)(dtUserTimeTo - dtIntructionTime);
                                if (ts != null && ts.Days >= 0)
                                {
                                    remedyCount.DAY_COUNT = ts.Days + 1;
                                }
                            }

                            _RemedyCountADOs.Add(remedyCount);
                        }


                        var _expMestMetyReqGroups = _expMestMedicines.GroupBy(p => new { p.TDL_MEDICINE_TYPE_ID, p.TUTORIAL }).Select(p => p.ToList()).ToList();
                        this.sum_medi_mate += _expMestMetyReqGroups.Count();

                        int d = 0;


                        foreach (var itemExpMestMetyReq in _expMestMetyReqGroups)
                        {
                            ExpMestMetyReqADO group = new ExpMestMetyReqADO(itemExpMestMetyReq[0]);
                            group.TRACKING_ID = _tracking.ID;

                            //Viec 26771: nhan dien thuoc cap ve (mang don ve) theo don -> phieu xuat -> dong thuoc (giong Mps000262)
                            bool isHomePres = itemServiceReq.IS_HOME_PRES == 1
                                || itemExpMest.IS_HOME_PRES == 1
                                || itemExpMestMetyReq.Exists(o => o.IS_HOME_PRES_LINE == 1);
                            group.IS_HOME_PRES = isHomePres ? 1 : 0;
                            group.HOME_PRES_STR = isHomePres ? "(Mang về)" : "";

                            DateTime? dtIntructionTime = null;

                            if (itemByServiceReq.USE_TIME.HasValue)
                                dtIntructionTime = System.DateTime.ParseExact(itemByServiceReq.USE_TIME.ToString(), "yyyyMMddHHmmss",
                                      System.Globalization.CultureInfo.InvariantCulture);
                            else if (itemExpMest.TDL_INTRUCTION_TIME > 0)
                                dtIntructionTime = System.DateTime.ParseExact(itemExpMest.TDL_INTRUCTION_TIME.ToString(), "yyyyMMddHHmmss",
                                     System.Globalization.CultureInfo.InvariantCulture);
                            if (group.USE_TIME_TO > 0 && dtIntructionTime != null)
                            {

                                DateTime dtUserTimeTo = System.DateTime.ParseExact(group.USE_TIME_TO.ToString(), "yyyyMMddHHmmss",
                                                       System.Globalization.CultureInfo.InvariantCulture);
                                TimeSpan ts = new TimeSpan();
                                ts = (TimeSpan)(dtUserTimeTo - dtIntructionTime);
                                if (ts != null && ts.Days >= 0)
                                {
                                    group.NUMBER_USE_DAY = ts.Days + 1;
                                }
                            }

                            //group.NUMBER_USE_DAY = group.USE_TIME_TO - itemExpMest.TDL_INTRUCTION_TIME + 1;

                            var expMestMedicinesDutru = itemExpMestMetyReq.Where(o => _ServiceReqDuTrus.Select(p => p.ID).Contains(o.TDL_SERVICE_REQ_ID ?? 0)).ToList();

                            if (expMestMedicinesDutru != null && expMestMedicinesDutru.Count > 0)
                            {
                                group.AMOUNTDuTru = expMestMedicinesDutru.Sum(p => p.AMOUNT);
                            }

                            var expMestMedicinesTHDT = itemExpMestMetyReq.Where(o => _ServiceReqTHDT.Select(p => p.ID).Contains(o.TDL_SERVICE_REQ_ID ?? 0)).ToList();

                            if (expMestMedicinesTHDT != null && expMestMedicinesTHDT.Count > 0)
                            {
                                group.AMOUNTTHDT = expMestMedicinesTHDT.Sum(p => p.AMOUNT);
                            }

                            group.AMOUNT = itemExpMestMetyReq.Sum(p => p.AMOUNT);
                            var medicineTypeName = rdo._MedicineTypes.FirstOrDefault(p => p.ID == group.TDL_MEDICINE_TYPE_ID);
                            if (medicineTypeName != null)
                            {
                                group.MEDICINE_USE_FORM_ID = medicineTypeName.MEDICINE_USE_FORM_ID;
                                group.DOSAGE_FORM_NAME = medicineTypeName.DOSAGE_FORM;
                                group.MEDICINE_GROUP_ID = medicineTypeName.MEDICINE_GROUP_ID;

                                group.MEDICINE_TYPE_NAME = medicineTypeName.MEDICINE_TYPE_NAME;
                                group.MEDICINE_TYPE_CODE = medicineTypeName.MEDICINE_TYPE_CODE;
                                //if (rdo._WorkPlaceSDO != null && rdo._WorkPlaceSDO.IsShowMedicineLine)
                                //{
                                group.MEDICINE_LINE_ID = medicineTypeName.MEDICINE_LINE_ID != null ? medicineTypeName.MEDICINE_LINE_ID : 0;
                                group.MEDICINE_LINE_CODE = medicineTypeName.MEDICINE_LINE_CODE;
                                group.MEDICINE_LINE_NAME = string.IsNullOrEmpty(medicineTypeName.MEDICINE_LINE_NAME) ? "Không xác định" : medicineTypeName.MEDICINE_LINE_NAME;
                                group.MEDICINE_LINE_NUM_ORDER = medicineTypeName.MEDICINE_LINE_NUM_ORDER;
                                //}

                                group.SERVICE_UNIT_CODE = medicineTypeName.SERVICE_UNIT_CODE;
                                group.SERVICE_UNIT_NAME = medicineTypeName.SERVICE_UNIT_NAME;
                                group.MEDICINE_USE_FORM_NAME = medicineTypeName.MEDICINE_USE_FORM_NAME;
                                group.CONCENTRA = medicineTypeName.CONCENTRA;

                                group.IS_NOT_TREATMENT_DAY_COUNT = medicineTypeName.IS_NOT_TREATMENT_DAY_COUNT;

                                group.INTRUCTION_DATE = itemServiceReq.INTRUCTION_DATE;
                                group.INTRUCTION_TIME = itemServiceReq.INTRUCTION_TIME;
                                group.ASSIGN_TIME_TO = itemServiceReq.ASSIGN_TIME_TO;
                                group.USED_FOR_TRACKING_ID = itemServiceReq.USED_FOR_TRACKING_ID;

                                group.USE_TIME = itemServiceReq.USE_TIME;
                                group.SERVICE_REQ_TYPE_ID = itemServiceReq.SERVICE_REQ_TYPE_ID;
                                group.USE_TIME_AND_INTRUCTION_TIME = itemServiceReq.USE_TIME.HasValue ? (itemServiceReq.USE_TIME / 1000000) : (itemServiceReq.INTRUCTION_TIME / 1000000);

                                //group.INTRUCTION_TIME_STR = itemServiceReq.INTRUCTION_TIME;

                                var userForm = rdo._MedicineUseForms.FirstOrDefault(p => p.ID == medicineTypeName.MEDICINE_USE_FORM_ID && p.IS_ACTIVE == 1);
                                group.MEDICINE_USE_FORM_ID = medicineTypeName.MEDICINE_USE_FORM_ID;
                                group.ACTIVE_INGR_BHYT_CODE = medicineTypeName.ACTIVE_INGR_BHYT_CODE;
                                group.ACTIVE_INGR_BHYT_NAME = medicineTypeName.ACTIVE_INGR_BHYT_NAME;
                                group.NUM_ORDER_BY_USE_FORM = userForm != null ? userForm.NUM_ORDER ?? 0 : 0;

                                group.CONVERT_RATIO = medicineTypeName.CONVERT_RATIO;
                                group.CONVERT_UNIT_CODE = medicineTypeName.CONVERT_UNIT_CODE;
                                group.CONVERT_UNIT_NAME = medicineTypeName.CONVERT_UNIT_NAME;
                                group.CONVERT_AMOUNT = medicineTypeName.CONVERT_RATIO.HasValue ? (decimal?)Math.Round(group.AMOUNT * medicineTypeName.CONVERT_RATIO.Value, Math.Max(0, 6 - (Math.Floor(Math.Abs(medicineTypeName.CONVERT_RATIO.Value)) >= 1 ? Math.Floor(Math.Abs(medicineTypeName.CONVERT_RATIO.Value)).ToString("0", System.Globalization.CultureInfo.InvariantCulture).Length : 0)), MidpointRounding.AwayFromZero) : null;//48132: round converted amount

                                #region ---- MEDICINE_GROUP_ID------

                                if (medicineTypeName.IS_TREATMENT_DAY_COUNT == 1 && _DicCountNumberByTypes != null && _DicCountNumberByTypes.Count > 0
                                   && _DicCountNumberByTypes.ContainsKey(medicineTypeName.ID) && medicineTypeName.IS_NOT_TREATMENT_DAY_COUNT != 1)
                                {
                                    var _DataNumberByType = _DicCountNumberByTypes[medicineTypeName.ID].FirstOrDefault(p => p.INTRUCTION_DATE == (itemServiceReq.USE_TIME ?? itemServiceReq.INTRUCTION_DATE) && p.MEDICINE_TYPE_ID == itemExpMestMetyReq[0].TDL_MEDICINE_TYPE_ID);
                                    Inventec.Common.Logging.LogSystem.Debug("medicineTypeName.IS_TREATMENT_DAY_COUNT: " + medicineTypeName.IS_TREATMENT_DAY_COUNT);
                                    if (_DataNumberByType != null)
                                    {
                                        group.NUMBER_BY_TYPE = (long)_DataNumberByType.num;
                                    }
                                }

                                if (medicineTypeName.IS_TREATMENT_DAY_COUNT == 1 && _DicCountNumberByTypes_InOut != null && _DicCountNumberByTypes_InOut.Count > 0
                               && _DicCountNumberByTypes_InOut.ContainsKey(medicineTypeName.ID) && medicineTypeName.IS_NOT_TREATMENT_DAY_COUNT != 1)
                                {
                                    var _DataNumberByType_InOut = _DicCountNumberByTypes_InOut[medicineTypeName.ID].FirstOrDefault(p => p.INTRUCTION_DATE == (itemServiceReq.USE_TIME ?? itemServiceReq.INTRUCTION_DATE) && p.MEDICINE_TYPE_ID == itemExpMestMetyReq[0].TDL_MEDICINE_TYPE_ID);

                                    if (_DataNumberByType_InOut != null)
                                    {
                                        group.NUMBER_BY_TYPE_IN_OUT = (long)_DataNumberByType_InOut.num;
                                    }
                                }

                                if (medicineTypeName.IS_TREATMENT_DAY_COUNT == 1 && _DicCountNumberActives != null && _DicCountNumberActives.Count > 0
                                       && !String.IsNullOrEmpty(medicineTypeName.ACTIVE_INGR_BHYT_CODE) && medicineTypeName.IS_NOT_TREATMENT_DAY_COUNT != 1)
                                {
                                    if (_DicCountNumberActives.ContainsKey(medicineTypeName.ACTIVE_INGR_BHYT_CODE))
                                    {
                                        var _DataNumber = _DicCountNumberActives[medicineTypeName.ACTIVE_INGR_BHYT_CODE].FirstOrDefault(p => p.INTRUCTION_DATE == group.USE_TIME_AND_INTRUCTION_TIME && p.ACTIVE_INGR_BHYT_CODE == medicineTypeName.ACTIVE_INGR_BHYT_CODE);
                                        if (_DataNumber != null)
                                        {
                                            group.NUMBER_ACTIVE_INGR = (long)_DataNumber.num;
                                        }
                                    }
                                }
                                else
                                    group.NUMBER_ACTIVE_INGR = null;

                                if (medicineTypeName.MEDICINE_GROUP_ID > 0)
                                {
                                    group.MEDICINE_GROUP_ID = medicineTypeName.MEDICINE_GROUP_ID;

                                    group.GROUP_BHYT = "X";

                                    var MedicineGroup = BackendDataWorker.Get<HIS_MEDICINE_GROUP>().FirstOrDefault(o => o.ID == medicineTypeName.MEDICINE_GROUP_ID);

                                    group.MEDICINE_GROUP_NUM_ORDER = (MedicineGroup != null) ? MedicineGroup.NUM_ORDER : null;

                                    group.IS_NUMBERED_TRACKING = (MedicineGroup != null) ? MedicineGroup.IS_NUMBERED_TRACKING : null;

                                    Inventec.Common.Logging.LogSystem.Debug(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => _DicCountNumbers), _DicCountNumbers)
                                        + "____medicineTypeName.MEDICINE_GROUP_ID=" + medicineTypeName.MEDICINE_GROUP_ID);
                                    if (_DicCountNumbers != null && _DicCountNumbers.Count > 0
                                        && _DicCountNumbers.ContainsKey(medicineTypeName.MEDICINE_GROUP_ID ?? 0))
                                    {
                                        var _DataNumber = _DicCountNumbers[medicineTypeName.MEDICINE_GROUP_ID ?? 0].FirstOrDefault(p => p.INTRUCTION_DATE == (itemServiceReq.USE_TIME ?? itemServiceReq.INTRUCTION_DATE) && p.MEDICINE_TYPE_ID == itemExpMestMetyReq[0].TDL_MEDICINE_TYPE_ID);
                                        if (_DataNumber != null)
                                        {
                                            //group.Num_Order_by_group = _DataNumber.Num_Order;
                                            //group.Num_Order_by_group dùng để săp xếp thuốc Theo loại thuốc: Thuốc phóng xạ >> Thuốc độc >> Thuốc hướng thần, gây nghiện, corticoid, kháng sinh (sắp xếp theo đường dùng quy định ở TT23)>> Thuốc thường (sắp xếp theo đường dùng quy định ở TT23)
                                            if (medicineTypeName.IS_NOT_TREATMENT_DAY_COUNT != 1)
                                            {
                                                group.NUMBER_H_N = (long)_DataNumber.num;
                                            }

                                            //if (rdo._WorkPlaceSDO != null && rdo._WorkPlaceSDO.IsOrderByType)
                                            //{
                                            if (medicineTypeName.MEDICINE_GROUP_ID == IMSys.DbConfig.HIS_RS.HIS_MEDICINE_GROUP.ID__GN)//GayNghien..2.4
                                            {
                                                group.TYPE_ID = 4;
                                                group.NUMBER_INTRUCTION_DATE = "(" + ToRoman(_DataNumber.num) + ")";
                                                group.Num_Order_by_group = 3;

                                            }
                                            else if (medicineTypeName.MEDICINE_GROUP_ID == IMSys.DbConfig.HIS_RS.HIS_MEDICINE_GROUP.ID__KS)//KhangSinh..2.1
                                            {
                                                group.TYPE_ID = 1;
                                                group.NUMBER_INTRUCTION_DATE = "(" + _DataNumber.num + ")";
                                                group.Num_Order_by_group = 3;

                                            }
                                            else if (medicineTypeName.MEDICINE_GROUP_ID == IMSys.DbConfig.HIS_RS.HIS_MEDICINE_GROUP.ID__HT)//HuongThan..2.5
                                            {
                                                group.TYPE_ID = 5;
                                                group.NUMBER_INTRUCTION_DATE = "(" + ToRoman(_DataNumber.num) + ")";
                                                group.Num_Order_by_group = 3;
                                            }
                                            else if (medicineTypeName.MEDICINE_GROUP_ID == IMSys.DbConfig.HIS_RS.HIS_MEDICINE_GROUP.ID__CO)//corticod..2.2
                                            {
                                                group.TYPE_ID = 2;
                                                group.NUMBER_INTRUCTION_DATE = "(" + ToRoman(_DataNumber.num) + ")";
                                                group.Num_Order_by_group = 3;
                                            }
                                            else if (medicineTypeName.MEDICINE_GROUP_ID == IMSys.DbConfig.HIS_RS.HIS_MEDICINE_GROUP.ID__LAO)//Lao..2.6
                                            {
                                                group.TYPE_ID = 6;
                                                group.NUMBER_INTRUCTION_DATE = "(" + ToRoman(_DataNumber.num) + ")";
                                                group.Num_Order_by_group = 4;
                                            }
                                            else if (medicineTypeName.MEDICINE_GROUP_ID == IMSys.DbConfig.HIS_RS.HIS_MEDICINE_GROUP.ID__PX)//phongxa..2.8
                                            {
                                                group.TYPE_ID = 8;
                                                group.NUMBER_INTRUCTION_DATE = "(" + ToRoman(_DataNumber.num) + ")";
                                                group.Num_Order_by_group = 1;
                                            }
                                            else if (medicineTypeName.MEDICINE_GROUP_ID == IMSys.DbConfig.HIS_RS.HIS_MEDICINE_GROUP.ID__DOC)//doc..2.9
                                            {
                                                group.TYPE_ID = 9;
                                                group.NUMBER_INTRUCTION_DATE = "(" + ToRoman(_DataNumber.num) + ")";
                                                group.Num_Order_by_group = 2;
                                            }
                                            else//ThuocKhac..Cho xg cuoi cung
                                            {
                                                group.TYPE_ID = 7;
                                                group.NUMBER_INTRUCTION_DATE = "(" + ToRoman(_DataNumber.num) + ")";
                                                group.Num_Order_by_group = 5;
                                            }
                                            //}
                                        }
                                    }

                                    if (_DicCountNumberByGroup != null && _DicCountNumberByGroup.Count > 0
                                        && _DicCountNumberByGroup.ContainsKey(medicineTypeName.MEDICINE_GROUP_ID ?? 0))
                                    {
                                        var _DataNumberByGroup = _DicCountNumberByGroup[medicineTypeName.MEDICINE_GROUP_ID ?? 0].FirstOrDefault(p => p.INTRUCTION_DATE == (itemServiceReq.USE_TIME ?? itemServiceReq.INTRUCTION_DATE) && p.MEDICINE_TYPE_ID == itemExpMestMetyReq[0].TDL_MEDICINE_TYPE_ID);
                                        if (_DataNumberByGroup != null)
                                        {
                                            if (medicineTypeName.IS_NOT_TREATMENT_DAY_COUNT != 1)
                                            {
                                                group.NUMBER_BY_GROUP = (long)_DataNumberByGroup.num;
                                            }
                                        }
                                    }
                                }
                                else//ThuocThuogn..2.3
                                {
                                    group.TYPE_ID = 3;
                                    group.Num_Order_by_group = 1000000000;
                                    group.MEDICINE_GROUP_NUM_ORDER = -1000000000;
                                }
                                #endregion
                            }

                            if (itemServiceReq.REMEDY_COUNT != null && itemServiceReq.REMEDY_COUNT > 0)
                            {
                                d++;
                                group.REMEDY_COUNT = itemServiceReq.REMEDY_COUNT;
                                group.Amount_By_Remedy_Count = Inventec.Common.Number.Convert.NumberToNumberRoundAuto((group.AMOUNT / group.REMEDY_COUNT) ?? 0, 2);
                                if (d == _expMestMetyReqGroups.Count)
                                {
                                    group.TUTORIAL_REMEDY = group.TUTORIAL;
                                }
                            }
                            this.IS_SHOW = "";

                            decimal totalNewAmount = group.AMOUNT - group.AMOUNT;
                            string amount_str = group.AMOUNT.ToString();
                            if ((Math.Ceiling(totalNewAmount) - totalNewAmount) == 0)
                            {
                                long _amount = Convert.ToInt64(group.AMOUNT);
                                if (_amount >= 1 && _amount < 10)
                                {
                                    amount_str = "0" + _amount;
                                }
                            }
                            group.AMOUNT_STR = amount_str;

                            group.TUTORIAL_WITH_ENTER = group.TUTORIAL;

                            if (group.AMOUNT - group.TH_AMOUNT == 0)
                            {
                                group.AMOUNT_TH = "Đã thu hồi";
                            }
                            else
                            {
                                group.AMOUNT_TEXT = "x " + group.AMOUNT + " " + group.SERVICE_UNIT_NAME;
                            }

                            if (group.TH_AMOUNT > 0)
                            {
                                group.TH_AMOUNT_STR = "(Thu hồi " + group.TH_AMOUNT + " " + group.SERVICE_UNIT_NAME + ")";
                            }
                            group.TDL_SERVICE_REQ_ID = itemServiceReq.ID;
                            _ExpMestMetyReqADOs.Add(group);
                            __ExpMestMetyReqADO_V2s.Add(group);

                            keyTamThan.Y_LENH += " - " + group.MEDICINE_TYPE_NAME + " x" + amount_str + " " + group.SERVICE_UNIT_NAME + ", " + group.MEDICINE_USE_FORM_NAME + "\r\n" + "     " + group.TUTORIAL + "\r\n";
                        }
                        _ExpMestMetyReqADOs = ProcessSortListExpMestMetyReq(_ExpMestMetyReqADOs);
                    }

                    if (rdo._WorkPlaceSDO != null && rdo._WorkPlaceSDO.IsShowMedicineLine)
                    {
                        var medicineGroups = __ExpMestMetyReqADO_V2s.GroupBy(o => new { o.MEDICINE_LINE_ID, o.TDL_MEDICINE_TYPE_ID });//Sua lai gom theo dong thuoc và laoi thuoc de xem so ngay y lenh
                        foreach (var g in medicineGroups)
                        {
                            ExpMestMetyReqADO adoV2 = new ExpMestMetyReqADO();
                            adoV2 = g.FirstOrDefault();

                            adoV2.AMOUNT = g.Sum(p => p.AMOUNT);
                            string descriptionV2 = "Y lệnh ngày ";
                            var intr = g.OrderBy(p => p.INTRUCTION_DATE).Select(p => p.INTRUCTION_DATE).Distinct().ToList();
                            adoV2.INTRUCTION_DAYS = intr.Count();
                            int ddd = 0;
                            foreach (var itemV2 in intr)
                            {
                                ddd++;
                                string date = Inventec.Common.DateTime.Convert.TimeNumberToDateString(itemV2);
                                descriptionV2 += date.Substring(0, 5) + (ddd == intr.Count() ? "" : ", ");
                            }
                            adoV2.DESCRIPTION_INTRUCTION_DAYS = descriptionV2;



                            _ExpMestMetyReqADOsV2.Add(adoV2);
                            _ExpMestMetyReqADOsV2 = ProcessSortListExpMestMetyReq(_ExpMestMetyReqADOsV2);
                        }


                        #region ---- new -----
                        var medicineGroupsV2 = __ExpMestMetyReqADO_V2s.GroupBy(o => new { o.MEDICINE_LINE_ID, o.EXP_MEST_ID, o.TDL_SERVICE_REQ_ID });
                        foreach (var g in medicineGroupsV2)
                        {
                            RemedyCountADO remedyCount = new RemedyCountADO();
                            remedyCount.MEDICINE_LINE_ID = g.First().MEDICINE_LINE_ID;
                            remedyCount.TRACKING_ID = _tracking.ID;

                            if (_RemedyCountADOs.Where(o => o.EXP_MEST_ID == g.FirstOrDefault().EXP_MEST_ID).Count() >= 1)
                            {
                                remedyCount.EXP_MEST_ID = 0;
                            }
                            else
                            {
                                remedyCount.EXP_MEST_ID = g.FirstOrDefault().EXP_MEST_ID ?? 0;
                            }
                            remedyCount.REMEDY_COUNT = g.FirstOrDefault().REMEDY_COUNT;
                            var tutorial = rdo._DicExpMestMedicines[g.FirstOrDefault().EXP_MEST_ID ?? 0].FirstOrDefault(o => !String.IsNullOrWhiteSpace(o.TUTORIAL));
                            remedyCount.TUTORIAL_REMEDY = tutorial != null ? tutorial.TUTORIAL : "";

                            var listExpMesMedicines = rdo._DicExpMestMedicines[g.FirstOrDefault().EXP_MEST_ID ?? 0];
                            long userTimeTo = listExpMesMedicines != null && listExpMesMedicines.Count > 0 ? listExpMesMedicines.Max(p => p.USE_TIME_TO ?? 0) : 0;
                            var serviceReqTime = _ServiceReqs.FirstOrDefault(p => p.ID == g.FirstOrDefault().TDL_SERVICE_REQ_ID);
                            long intructionTime = serviceReqTime != null ? serviceReqTime.INTRUCTION_TIME : 0;
                            if (userTimeTo > 0 && intructionTime > 0)
                            {
                                DateTime dtIntructionTime = System.DateTime.ParseExact(intructionTime.ToString(), "yyyyMMddHHmmss",
                                      System.Globalization.CultureInfo.InvariantCulture);
                                DateTime dtUserTimeTo = System.DateTime.ParseExact(userTimeTo.ToString(), "yyyyMMddHHmmss",
                                                       System.Globalization.CultureInfo.InvariantCulture);
                                TimeSpan ts = new TimeSpan();
                                ts = (TimeSpan)(dtUserTimeTo - dtIntructionTime);
                                if (ts != null && ts.Days >= 0)
                                {
                                    remedyCount.DAY_COUNT = ts.Days + 1;
                                }
                            }
                            _RemedyCountADOs.Add(remedyCount);
                        }
                        #endregion

                    }


                    Inventec.Common.Logging.LogSystem.Debug(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => __ExpMestMetyReqADO_V2s), __ExpMestMetyReqADO_V2s));
                    Inventec.Common.Logging.LogSystem.Debug(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => _ExpMestMetyReqADOsV2), _ExpMestMetyReqADOsV2));
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        /// <summary>
        /// Tiennv
        /// </summary>
        private void ProcessMedicineLine()
        {
            try
            {
                this.MedicineLineADOs = new List<MedicineLineADO>();
                if (this._ExpMestMetyReqADOs != null && this._ExpMestMetyReqADOs.Count > 0)
                {
                    var groups = (from a in this._ExpMestMetyReqADOs
                                  join c in this._RemedyCountADOs on a.EXP_MEST_ID equals c.EXP_MEST_ID
                                  select new
                                  {
                                      MEDICINE_TYPE_ID = a.TDL_MEDICINE_TYPE_ID,
                                      MEDICINE_LINE_ID = a.MEDICINE_LINE_ID,
                                      MEDICINE_LINE_NAME = a.MEDICINE_LINE_NAME,
                                      MEDICINE_LINE_CODE = a.MEDICINE_LINE_CODE,
                                      MEDICINE_LINE_NUM_ORDER = a.MEDICINE_LINE_NUM_ORDER,
                                      EXP_MEST_ID = a.EXP_MEST_ID,
                                      TRACKING_ID = c.TRACKING_ID
                                  })
                                  .OrderBy(o => o.MEDICINE_LINE_NUM_ORDER ?? 999999999)
                                    .GroupBy(o => new { o.MEDICINE_LINE_ID, o.TRACKING_ID });
                    foreach (var g in groups)
                    {
                        MedicineLineADO m = new MedicineLineADO();
                        m.EXP_MEST_ID = g.First().EXP_MEST_ID;
                        m.ID = g.First().MEDICINE_LINE_ID;
                        m.MEDICINE_LINE_NAME = g.First().MEDICINE_LINE_NAME;
                        m.TRACKING_ID = g.First().TRACKING_ID;
                        this.MedicineLineADOs.Add(m);
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        private void ServiceReqMetys()
        {
            try
            {
                if (_ServiceReqs != null && _ServiceReqs.Count > 0 && rdo._DicServiceReqMetys != null && rdo._DicServiceReqMetys.Count > 0)
                {
                    List<HIS_SERVICE_REQ_METY> dataMety = new List<HIS_SERVICE_REQ_METY>();

                    foreach (var itemByServiceReq in _ServiceReqs)
                    {
                        if (itemByServiceReq.IS_NOT_SHOW_OUT_MEDI_TRACKING == 1)
                            continue;
                        long item = itemByServiceReq.ID;
                        if (rdo._DicServiceReqMetys.ContainsKey(item))
                        {
                            dataMety.AddRange(rdo._DicServiceReqMetys[item]);
                        }
                    }
                    if (dataMety != null && dataMety.Count > 0)
                    {
                        _ServiceReqMetyADOs.AddRange((from r in dataMety where r.IS_SUB_PRES != 1 select new ServiceReqMetyADO(r, _tracking.ID, _ServiceReqs)).ToList());
                    }

                    if (_ServiceReqMetyADOs != null && _ServiceReqMetyADOs.Count > 0)
                    {
                        foreach (var item in _ServiceReqMetyADOs)
                        {
                            var check = rdo._MedicineTypes.FirstOrDefault(p => p.ID == item.MEDICINE_TYPE_ID);
                            item.ACTIVE_INGR_BHYT_CODE = check.ACTIVE_INGR_BHYT_CODE;
                            item.ACTIVE_INGR_BHYT_NAME = check.ACTIVE_INGR_BHYT_NAME;
                            item.MEDICINE_GROUP_ID = check.MEDICINE_GROUP_ID;
                            item.CONCENTRA = check.CONCENTRA;
                            var medicineTypeName = rdo._MedicineTypes.FirstOrDefault(p => p.ID == item.MEDICINE_TYPE_ID);
                            if (_DicCountNumberByGroup != null && _DicCountNumberByGroup.Count > 0
                                && _DicCountNumberByGroup.ContainsKey(medicineTypeName.MEDICINE_GROUP_ID ?? 0))
                            {
                                var _DataNumberByGroup = _DicCountNumberByGroup[medicineTypeName.MEDICINE_GROUP_ID ?? 0].FirstOrDefault(p => p.INTRUCTION_DATE == (item.USE_TIME ?? item.INTRUCTION_TIME_STR) && p.MEDICINE_TYPE_ID == item.MEDICINE_TYPE_ID);
                                if (_DataNumberByGroup != null)
                                {
                                    if (medicineTypeName.IS_NOT_TREATMENT_DAY_COUNT != 1)
                                    {
                                        item.NUMBER_BY_GROUP = (long)_DataNumberByGroup.num;
                                    }
                                }
                            }

                            if (medicineTypeName.IS_TREATMENT_DAY_COUNT == 1 && _DicCountNumberByTypes_InOut != null && _DicCountNumberByTypes_InOut.Count > 0
                              && _DicCountNumberByTypes_InOut.ContainsKey(medicineTypeName.ID) && medicineTypeName.IS_NOT_TREATMENT_DAY_COUNT != 1)
                            {
                                var _DataNumberByType_InOut = _DicCountNumberByTypes_InOut[medicineTypeName.ID].FirstOrDefault(p => p.INTRUCTION_DATE == (item.USE_TIME ?? item.INTRUCTION_TIME_STR) && p.MEDICINE_TYPE_ID == item.MEDICINE_TYPE_ID);

                                if (_DataNumberByType_InOut != null)
                                {
                                    item.NUMBER_BY_TYPE_IN_OUT = (long)_DataNumberByType_InOut.num;
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void ServiceReqMatys()
        {
            try
            {
                if (_ServiceReqs != null
                    && _ServiceReqs.Count > 0
                    && rdo._DicServiceReqMatys != null
                    && rdo._DicServiceReqMatys.Count > 0)
                {
                    List<HIS_SERVICE_REQ_MATY> dataMaty = new List<HIS_SERVICE_REQ_MATY>();

                    foreach (var itemByServiceReq in _ServiceReqs)
                    {
                        if (itemByServiceReq.IS_NOT_SHOW_OUT_MATE_TRACKING == 1)
                            continue;
                        long item = itemByServiceReq.ID;
                        if (rdo._DicServiceReqMatys.ContainsKey(item))
                        {
                            dataMaty.AddRange(rdo._DicServiceReqMatys[item]);
                        }
                    }
                    if (dataMaty != null && dataMaty.Count > 0)
                    {
                        foreach (var r in dataMaty)
                        {
                            if (r.IS_SUB_PRES != 1)
                            {
                                var materialTypeName = rdo._MaterialTypes.FirstOrDefault(p => p.ID == r.MATERIAL_TYPE_ID);
                                if (materialTypeName != null)
                                {
                                    if (materialTypeName.IS_NOT_SHOW_TRACKING == 1)
                                        continue;
                                }
                                _ServiceReqMatyADOs.Add(new ServiceReqMatyADO(r, this._tracking.ID, _ServiceReqs));
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void Materials()
        {
            try
            {
                if (_ServiceReqs != null && _ServiceReqs.Count > 0)
                {
                    //1.Lay tu danh sach yeu cau

                    foreach (var itemByServiceReq in _ServiceReqs)
                    {
                        if (itemByServiceReq.IS_NOT_SHOW_MATERIAL_TRACKING == 1)
                            continue;
                        long SerId = itemByServiceReq.ID;
                        var itemServiceReq = rdo._DicServiceReqs.ContainsKey(SerId) ? rdo._DicServiceReqs[SerId] : null;
                        var itemExpMest = rdo._DicHisExpMests.ContainsKey(SerId) ? rdo._DicHisExpMests[SerId] : null;
                        if (itemServiceReq == null || itemExpMest == null)
                            continue;
                        //VT
                        if (rdo._DicExpMestMaterials != null && rdo._DicExpMestMaterials.Count > 0)
                        {
                            List<HIS_EXP_MEST_MATERIAL> _expMestMaterials = new List<HIS_EXP_MEST_MATERIAL>();
                            if (rdo._DicExpMestMaterials.ContainsKey(itemExpMest.ID))
                            {
                                _expMestMaterials = rdo._DicExpMestMaterials[itemExpMest.ID].OrderBy(p => p.NUM_ORDER).ToList();
                            }
                            if (_expMestMaterials != null && _expMestMaterials.Count > 0)
                            {
                                _expMestMaterials = _expMestMaterials.OrderBy(p => p.NUM_ORDER).ToList();
                                this.sum_medi_mate += _expMestMaterials.Count();
                            }
                            foreach (var itemMate in _expMestMaterials)
                            {
                                ExpMestMatyReqADO ado = new ExpMestMatyReqADO(itemMate);

                                ado.TRACKING_ID = _tracking.ID;

                                var materialTypeName = rdo._MaterialTypes.FirstOrDefault(p => p.ID == ado.TDL_MATERIAL_TYPE_ID);
                                if (materialTypeName != null)
                                {
                                    if (materialTypeName.IS_NOT_SHOW_TRACKING == 1)
                                        continue;
                                    ado.MATERIAL_TYPE_NAME = materialTypeName.MATERIAL_TYPE_NAME;
                                    ado.MATERIAL_TYPE_CODE = materialTypeName.MATERIAL_TYPE_CODE;
                                    ado.SERVICE_UNIT_CODE = materialTypeName.SERVICE_UNIT_CODE;
                                    ado.SERVICE_UNIT_NAME = materialTypeName.SERVICE_UNIT_NAME;
                                    ado.CONCENTRA = materialTypeName.CONCENTRA;
                                    ado.CONVERT_RATIO = materialTypeName.CONVERT_RATIO;
                                    ado.CONVERT_UNIT_CODE = materialTypeName.CONVERT_UNIT_CODE;
                                    ado.CONVERT_UNIT_NAME = materialTypeName.CONVERT_UNIT_NAME;
                                    ado.CONVERT_AMOUNT = materialTypeName.CONVERT_RATIO.HasValue ? (decimal?)Math.Round(ado.AMOUNT * materialTypeName.CONVERT_RATIO.Value, Math.Max(0, 6 - (Math.Floor(Math.Abs(materialTypeName.CONVERT_RATIO.Value)) >= 1 ? Math.Floor(Math.Abs(materialTypeName.CONVERT_RATIO.Value)).ToString("0", System.Globalization.CultureInfo.InvariantCulture).Length : 0)), MidpointRounding.AwayFromZero) : null;//48132: round converted amount
                                }
                                decimal totalNewAmount = ado.AMOUNT - ado.AMOUNT;
                                string amount_str = ado.AMOUNT.ToString();
                                if ((Math.Ceiling(totalNewAmount) - totalNewAmount) == 0)
                                {
                                    long _amount = Convert.ToInt64(ado.AMOUNT);
                                    if (_amount >= 1 && _amount < 10)
                                    {
                                        amount_str = "0" + _amount;
                                    }
                                }
                                ado.AMOUNT_STR = amount_str;
                                ado.INTRUCTION_TIME = itemByServiceReq.INTRUCTION_DATE;
                                ado.USED_FOR_TRACKING_ID = itemByServiceReq.USED_FOR_TRACKING_ID;
                                ado.USE_TIME = itemByServiceReq.USE_TIME;

                                _ExpMestMatyReqADOs.Add(ado);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void Services()
        {
            try
            {
                List<HIS_SERE_SERV> sereServCLSByTracking = new List<HIS_SERE_SERV>();
                if (_ServiceReqs != null && _ServiceReqs.Count > 0)
                {
                    foreach (var item in _ServiceReqs)
                    {
                        if (rdo._DicSereServs.ContainsKey(item.ID))
                        {
                            sereServCLSByTracking.AddRange(
                                rdo._DicSereServs[item.ID].Where(p =>
                                    p.TDL_SERVICE_TYPE_ID != IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__THUOC
                                    && p.TDL_SERVICE_TYPE_ID != IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__VT
                                    && p.TDL_SERVICE_TYPE_ID != IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__MAU
                                    && p.TDL_SERVICE_TYPE_ID != IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__KH
                                    && p.TDL_SERVICE_TYPE_ID != IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__TT
                                    && (!p.IS_NO_EXECUTE.HasValue || p.IS_NO_EXECUTE != 1)).ToList());
                        }
                    }
                    if (sereServCLSByTracking != null && sereServCLSByTracking.Count > 0)
                    {
                        foreach (var item in sereServCLSByTracking)
                        {
                            ServiceCLS group = new ServiceCLS(item);
                            group.TRACKING_ID = _tracking.ID;
                            var sereServExt = rdo._SereServExts.FirstOrDefault(p => p.SERE_SERV_ID == item.ID);
                            if (sereServExt != null)
                                group.INSTRUCTION_NOTE = sereServExt.INSTRUCTION_NOTE;
                            var serviceReq = _ServiceReqs.FirstOrDefault(o => o.ID == item.SERVICE_REQ_ID);
                            group.USE_TIME = serviceReq != null ? serviceReq.USE_TIME : null;
                            _ServiceCLSSplits.Add(group);
                        }
                    }
                    else
                    {
                        ServiceCLS group = new ServiceCLS();
                        group.TRACKING_ID = _tracking.ID;
                        _ServiceCLSs.Add(group);
                        return;
                    }

                    if (sereServCLSByTracking.Select(o => o.TDL_INTRUCTION_DATE).Distinct().Count() == 1)
                    {
                        var CLSGroup = sereServCLSByTracking.GroupBy(p => p.TDL_SERVICE_TYPE_ID).Select(x => x.ToList()).ToList();

                        string ServiceTypeNameOld = "";

                        foreach (var itemGroups in CLSGroup)
                        {
                            string serviceName = "";
                            var serviceType = rdo._ServiceTypes.FirstOrDefault(p => p.ID == itemGroups[0].TDL_SERVICE_TYPE_ID);

                            string ServiceTypeName = (serviceType != null ? serviceType.SERVICE_TYPE_NAME : "Không xác định") + ": ";

                            var itemGroupAmount = itemGroups.GroupBy(o => o.AMOUNT).ToList();
                            foreach (var itemAmount in itemGroupAmount)
                            {
                                ServiceCLS group = new ServiceCLS(itemGroups[0]);

                                if (ServiceTypeName != ServiceTypeNameOld)
                                {
                                    group.SERVICE_TYPE_NAME = (serviceType != null ? serviceType.SERVICE_TYPE_NAME : "Không xác định") + ": ";
                                    ServiceTypeNameOld = group.SERVICE_TYPE_NAME;
                                }
                                bool IsHasSereServ = false;
                                foreach (var item in itemAmount)
                                {
                                    var sereServExt = rdo._SereServExts.FirstOrDefault(p => p.SERE_SERV_ID == item.ID);
                                    if (_ServiceReqDuTrus != null && _ServiceReqDuTrus.Count > 0 && _ServiceReqDuTrus.Exists(o => o.ID == item.SERVICE_REQ_ID))
                                        continue;
                                    if (_ServiceReqTHDT != null && _ServiceReqTHDT.Count > 0 && _ServiceReqTHDT.Exists(o => o.ID == item.SERVICE_REQ_ID))
                                        continue;
                                    if (sereServExt != null && !String.IsNullOrEmpty(sereServExt.INSTRUCTION_NOTE))
                                    {
                                        group.SERVICE_NAME += item.TDL_SERVICE_NAME + ": " + sereServExt.INSTRUCTION_NOTE + "; ";
                                        group.INSTRUCTION_NOTE = sereServExt.INSTRUCTION_NOTE;
                                    }
                                    else
                                    {
                                        group.SERVICE_NAME += item.TDL_SERVICE_NAME + "; ";
                                    }
                                    var serviceReq = _ServiceReqs.FirstOrDefault(o => o.ID == item.SERVICE_REQ_ID);
                                    group.serviceSplits.Add(new ServiceCLS() { SERVICE_NAME = item.TDL_SERVICE_NAME, INSTRUCTION_NOTE = sereServExt != null && !string.IsNullOrEmpty(sereServExt.INSTRUCTION_NOTE) ? sereServExt.INSTRUCTION_NOTE : null, USE_TIME = serviceReq != null ? serviceReq.USE_TIME : null, TDL_SERVICE_UNIT_ID = item.TDL_SERVICE_UNIT_ID, SERVICE_ID = item.SERVICE_ID, AMOUNT = item.AMOUNT, TDL_INTRUCTION_TIME = item.TDL_INTRUCTION_TIME });
                                    group.IsGoupService = true;
                                    group.TRACKING_ID = _tracking.ID;
                                    serviceName += item.TDL_SERVICE_NAME + "; ";
                                    group.AMOUNT = item.AMOUNT;
                                    var numOrderServiceType = rdo._ServiceTypes.FirstOrDefault(o => o.ID == item.TDL_SERVICE_TYPE_ID);
                                    if (numOrderServiceType != null)
                                        group.NUM_ORDER_SERVICE_TYPE = numOrderServiceType.NUM_ORDER;
                                    IsHasSereServ = true;
                                }
                                if (IsHasSereServ)
                                    _ServiceCLSs.Add(group);
                            }
                            keyTamThan.Y_LENH += " -" + (serviceType != null ? serviceType.SERVICE_TYPE_NAME : "Không xác định") + " :" + serviceName + "\r\n";
                        }
                    }
                    else
                    {
                        var CLSGroupDate = sereServCLSByTracking.GroupBy(o => o.TDL_INTRUCTION_DATE).Select(x => x.ToList()).ToList();
                        foreach (var ItemCLSDate in CLSGroupDate)
                        {
                            var CLSGroup = ItemCLSDate.GroupBy(p => p.TDL_SERVICE_TYPE_ID).Select(x => x.ToList()).ToList();

                            string ServiceTypeNameOld = "";

                            foreach (var itemGroups in CLSGroup)
                            {
                                string serviceName = "";
                                var serviceType = rdo._ServiceTypes.FirstOrDefault(p => p.ID == itemGroups[0].TDL_SERVICE_TYPE_ID);

                                string ServiceTypeName = (serviceType != null ? serviceType.SERVICE_TYPE_NAME : "Không xác định") + ": ";

                                var itemGroupAmount = itemGroups.GroupBy(o => o.AMOUNT).ToList();
                                foreach (var itemAmount in itemGroupAmount)
                                {
                                    ServiceCLS group = new ServiceCLS(itemGroups[0]);

                                    if (ServiceTypeName != ServiceTypeNameOld)
                                    {
                                        group.SERVICE_TYPE_NAME = (serviceType != null ? serviceType.SERVICE_TYPE_NAME : "Không xác định") + ": ";
                                        ServiceTypeNameOld = group.SERVICE_TYPE_NAME;
                                    }

                                    bool IsHasSereServ = false;
                                    foreach (var item in itemAmount)
                                    {
                                        var sereServExt = rdo._SereServExts.FirstOrDefault(p => p.SERE_SERV_ID == item.ID);
                                        if (_ServiceReqDuTrus != null && _ServiceReqDuTrus.Count > 0 && _ServiceReqDuTrus.Exists(o => o.ID == item.SERVICE_REQ_ID))
                                            continue;
                                        if (_ServiceReqTHDT != null && _ServiceReqTHDT.Count > 0 && _ServiceReqTHDT.Exists(o => o.ID == item.SERVICE_REQ_ID))
                                            continue;
                                        if (sereServExt != null && !String.IsNullOrEmpty(sereServExt.INSTRUCTION_NOTE))
                                        {
                                            group.SERVICE_NAME += item.TDL_SERVICE_NAME + ": " + sereServExt.INSTRUCTION_NOTE + "; ";
                                            group.INSTRUCTION_NOTE = sereServExt.INSTRUCTION_NOTE;
                                        }
                                        else
                                        {
                                            group.SERVICE_NAME += item.TDL_SERVICE_NAME + "; ";
                                        }
                                        var serviceReq = _ServiceReqs.FirstOrDefault(o => o.ID == item.SERVICE_REQ_ID);
                                        group.serviceSplits.Add(new ServiceCLS() { SERVICE_NAME = item.TDL_SERVICE_NAME, INSTRUCTION_NOTE = sereServExt != null && !string.IsNullOrEmpty(sereServExt.INSTRUCTION_NOTE) ? sereServExt.INSTRUCTION_NOTE : null, USE_TIME = serviceReq != null ? serviceReq.USE_TIME : null, TDL_SERVICE_UNIT_ID = item.TDL_SERVICE_UNIT_ID, SERVICE_ID = item.SERVICE_ID, AMOUNT = item.AMOUNT, TDL_INTRUCTION_TIME = item.TDL_INTRUCTION_TIME });
                                        group.IsGoupService = true;
                                        group.TRACKING_ID = _tracking.ID;
                                        serviceName += item.TDL_SERVICE_NAME + "; ";
                                        group.AMOUNT = item.AMOUNT;
                                        var numOrderServiceType = rdo._ServiceTypes.FirstOrDefault(o => o.ID == item.TDL_SERVICE_TYPE_ID);
                                        if (numOrderServiceType != null)
                                            group.NUM_ORDER_SERVICE_TYPE = numOrderServiceType.NUM_ORDER;
                                        IsHasSereServ = true;
                                    }
                                    if (IsHasSereServ)
                                        _ServiceCLSs.Add(group);
                                }
                                keyTamThan.Y_LENH += " -" + (serviceType != null ? serviceType.SERVICE_TYPE_NAME : "Không xác định") + " :" + serviceName + "\r\n";
                            }
                        }
                    }
                }
                else
                {
                    ServiceCLS group = new ServiceCLS();
                    group.TRACKING_ID = _tracking.ID;
                    _ServiceCLSs.Add(group);
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void ServiceOrders()
        {
            try
            {
                List<HIS_SERE_SERV> sereServCLSOrderByTracking = new List<HIS_SERE_SERV>();
                if (_ServiceReqs != null && _ServiceReqs.Count > 0)
                {
                    foreach (var item in _ServiceReqs)
                    {
                        if (rdo._DicSereServs.ContainsKey(item.ID))
                        {
                            sereServCLSOrderByTracking.AddRange(
                                rdo._DicSereServs[item.ID].Where(p =>
                                    p.TDL_SERVICE_TYPE_ID != IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__THUOC
                                    && p.TDL_SERVICE_TYPE_ID != IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__VT
                                    && p.TDL_SERVICE_TYPE_ID != IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__MAU
                                    && p.TDL_SERVICE_TYPE_ID != IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__KH
                                    && (!p.IS_NO_EXECUTE.HasValue || p.IS_NO_EXECUTE != 1)).ToList());
                        }
                    }
                    if (sereServCLSOrderByTracking != null && sereServCLSOrderByTracking.Count > 0)
                    {
                    }
                    else
                    {
                        ServiceCLS group = new ServiceCLS();
                        group.TRACKING_ID = _tracking.ID;
                        _ServiceCLSOrders.Add(group);
                        _ServiceCLSSplitXNs.Add(group);
                        return;
                    }

                    if (sereServCLSOrderByTracking.Select(o => o.TDL_INTRUCTION_DATE).Distinct().Count() == 1)
                    {
                        var CLSGroup = sereServCLSOrderByTracking.GroupBy(p => p.TDL_SERVICE_TYPE_ID).Select(x => x.ToList()).ToList();

                        string ServiceTypeNameOld = "";

                        foreach (var itemGroups in CLSGroup)
                        {
                            string serviceName = "";
                            var serviceType = rdo._ServiceTypes.FirstOrDefault(p => p.ID == itemGroups[0].TDL_SERVICE_TYPE_ID);

                            string ServiceTypeName = (serviceType != null ? serviceType.SERVICE_TYPE_NAME : "Không xác định") + ": ";

                            var itemGroupAmount = itemGroups.GroupBy(o => o.AMOUNT).ToList();
                            foreach (var itemAmount in itemGroupAmount)
                            {
                                ServiceCLS group = new ServiceCLS(itemGroups[0]);

                                if (ServiceTypeName != ServiceTypeNameOld)
                                {
                                    group.SERVICE_TYPE_NAME = (serviceType != null ? serviceType.SERVICE_TYPE_NAME : "Không xác định") + ": ";
                                    ServiceTypeNameOld = group.SERVICE_TYPE_NAME;
                                }

                                if (itemGroups[0].TDL_SERVICE_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__PT)
                                {
                                    group.TYPE_ID = 1;
                                }
                                else if (itemGroups[0].TDL_SERVICE_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__TT)
                                {
                                    foreach (var item in itemAmount)
                                    {
                                        ServiceCLS groupTT = new ServiceCLS(item);
                                        groupTT.TYPE_ID = 2;

                                        groupTT.SERVICE_TYPE_NAME = (serviceType != null ? serviceType.SERVICE_TYPE_NAME : "Không xác định") + ": ";

                                        var sereServExt = rdo._SereServExts.FirstOrDefault(p => p.SERE_SERV_ID == item.ID);
                                        if (sereServExt != null && !String.IsNullOrEmpty(sereServExt.INSTRUCTION_NOTE))
                                        {
                                            groupTT.SERVICE_NAME = "- " + item.TDL_SERVICE_NAME + ": " + sereServExt.INSTRUCTION_NOTE + "; ";
                                            groupTT.INSTRUCTION_NOTE = sereServExt.INSTRUCTION_NOTE;
                                        }
                                        else
                                        {
                                            groupTT.SERVICE_NAME = "- " + item.TDL_SERVICE_NAME + "; ";
                                        }
                                        groupTT.TRACKING_ID = _tracking.ID;
                                        serviceName += item.TDL_SERVICE_NAME + "; ";
                                        groupTT.AMOUNT = item.AMOUNT;
                                        _ServiceCLSOrders.Add(groupTT);

                                        ServiceCLS groupTT_Split = new ServiceCLS(groupTT);
                                        if (sereServExt != null && !String.IsNullOrEmpty(sereServExt.INSTRUCTION_NOTE))
                                        {
                                            groupTT_Split.SERVICE_NAME = item.TDL_SERVICE_NAME + ": " + sereServExt.INSTRUCTION_NOTE;
                                            groupTT_Split.INSTRUCTION_NOTE = sereServExt.INSTRUCTION_NOTE;
                                        }
                                        else
                                        {
                                            groupTT_Split.SERVICE_NAME = item.TDL_SERVICE_NAME;
                                        }
                                        _ServiceCLSSplitXNs.Add(groupTT_Split);
                                    }
                                }
                                else if (itemGroups[0].TDL_SERVICE_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__XN)
                                {
                                    foreach (var item in itemAmount)
                                    {
                                        var service = rdo._HisServiceViews.FirstOrDefault(o => o.ID == item.SERVICE_ID);

                                        ServiceCLS groupXN = new ServiceCLS(item);

                                        if (service != null && service.TEST_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_TEST_TYPE.ID__HH)
                                        {
                                            groupXN.TYPE_ID = 3;
                                        }
                                        else if (service != null && service.TEST_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_TEST_TYPE.ID__SH)
                                        {
                                            groupXN.TYPE_ID = 4;
                                        }
                                        else if (service != null && service.TEST_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_TEST_TYPE.ID__NT)
                                        {
                                            groupXN.TYPE_ID = 5;
                                        }
                                        else if (service != null && service.TEST_TYPE_ID == 9) // xét nghiệm phân
                                        {
                                            groupXN.TYPE_ID = 6;
                                        }
                                        else if (service != null && service.TEST_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_TEST_TYPE.ID__VS)
                                        {
                                            groupXN.TYPE_ID = 7;
                                        }
                                        else
                                        {
                                            groupXN.TYPE_ID = 8;
                                        }
                                        groupXN.TEST_TYPE_ID = service != null ? service.TEST_TYPE_ID : null;
                                        groupXN.TEST_TYPE_CODE = service != null ? service.TEST_TYPE_CODE : null;
                                        groupXN.TEST_TYPE_NAME = service != null ? service.TEST_TYPE_NAME : null;

                                        groupXN.SERVICE_TYPE_NAME = (serviceType != null ? serviceType.SERVICE_TYPE_NAME : "Không xác định") + ": ";

                                        var sereServExt = rdo._SereServExts.FirstOrDefault(p => p.SERE_SERV_ID == item.ID);
                                        if (sereServExt != null && !String.IsNullOrEmpty(sereServExt.INSTRUCTION_NOTE))
                                        {
                                            groupXN.SERVICE_NAME = "- " + item.TDL_SERVICE_NAME + ": " + sereServExt.INSTRUCTION_NOTE + "; ";
                                            groupXN.INSTRUCTION_NOTE = sereServExt.INSTRUCTION_NOTE;
                                        }
                                        else
                                        {
                                            groupXN.SERVICE_NAME = "- " + item.TDL_SERVICE_NAME + "; ";
                                        }
                                        groupXN.TRACKING_ID = _tracking.ID;
                                        serviceName += item.TDL_SERVICE_NAME + "; ";
                                        groupXN.AMOUNT = item.AMOUNT;
                                        _ServiceCLSOrders.Add(groupXN);

                                        ServiceCLS groupXN_Split = new ServiceCLS(groupXN);

                                        if (sereServExt != null && !String.IsNullOrEmpty(sereServExt.INSTRUCTION_NOTE))
                                        {
                                            groupXN_Split.SERVICE_NAME = item.TDL_SERVICE_NAME + ": " + sereServExt.INSTRUCTION_NOTE;
                                            groupXN_Split.INSTRUCTION_NOTE = sereServExt.INSTRUCTION_NOTE;
                                        }
                                        else
                                        {
                                            groupXN_Split.SERVICE_NAME = item.TDL_SERVICE_NAME;
                                        }
                                        _ServiceCLSSplitXNs.Add(groupXN_Split);
                                    }
                                }
                                else if (itemGroups[0].TDL_SERVICE_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__CDHA)
                                {
                                    group.TYPE_ID = 9;
                                }
                                else if (itemGroups[0].TDL_SERVICE_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__SA)
                                {
                                    group.TYPE_ID = 10;
                                }
                                else if (itemGroups[0].TDL_SERVICE_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__NS)
                                {
                                    group.TYPE_ID = 11;
                                }
                                else if (itemGroups[0].TDL_SERVICE_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__TDCN)
                                {
                                    group.TYPE_ID = 12;
                                }
                                else if (itemGroups[0].TDL_SERVICE_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__G)
                                {
                                    foreach (var item in itemAmount)
                                    {
                                        ServiceCLS groupG = new ServiceCLS(item);
                                        groupG.TYPE_ID = 13;

                                        groupG.SERVICE_TYPE_NAME = (serviceType != null ? serviceType.SERVICE_TYPE_NAME : "Không xác định") + ": ";

                                        var sereServExt = rdo._SereServExts.FirstOrDefault(p => p.SERE_SERV_ID == item.ID);
                                        if (sereServExt != null && !String.IsNullOrEmpty(sereServExt.INSTRUCTION_NOTE))
                                        {
                                            groupG.SERVICE_NAME = "- " + item.TDL_SERVICE_NAME + ": " + sereServExt.INSTRUCTION_NOTE + "; ";
                                            groupG.INSTRUCTION_NOTE = sereServExt.INSTRUCTION_NOTE;
                                        }
                                        else
                                        {
                                            groupG.SERVICE_NAME = "- " + item.TDL_SERVICE_NAME + "; ";
                                        }
                                        groupG.TRACKING_ID = _tracking.ID;
                                        serviceName += item.TDL_SERVICE_NAME + "; ";
                                        groupG.AMOUNT = item.AMOUNT;
                                        _ServiceCLSOrders.Add(groupG);

                                        ServiceCLS groupG_Split = new ServiceCLS(groupG);
                                        if (sereServExt != null && !String.IsNullOrEmpty(sereServExt.INSTRUCTION_NOTE))
                                        {
                                            groupG_Split.SERVICE_NAME = item.TDL_SERVICE_NAME + ": " + sereServExt.INSTRUCTION_NOTE;
                                        }
                                        else
                                        {
                                            groupG_Split.SERVICE_NAME = item.TDL_SERVICE_NAME;
                                        }
                                        _ServiceCLSSplitXNs.Add(groupG_Split);
                                    }
                                }

                                if (itemGroups[0].TDL_SERVICE_TYPE_ID != IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__TT && itemGroups[0].TDL_SERVICE_TYPE_ID != IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__G && itemGroups[0].TDL_SERVICE_TYPE_ID != IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__XN)
                                {
                                    foreach (var item in itemAmount)
                                    {
                                        var sereServExt = rdo._SereServExts.FirstOrDefault(p => p.SERE_SERV_ID == item.ID);
                                        if (sereServExt != null && !String.IsNullOrEmpty(sereServExt.INSTRUCTION_NOTE))
                                        {
                                            group.SERVICE_NAME += item.TDL_SERVICE_NAME + ": " + sereServExt.INSTRUCTION_NOTE + "; ";
                                            group.INSTRUCTION_NOTE = sereServExt.INSTRUCTION_NOTE;
                                        }
                                        else
                                        {
                                            group.SERVICE_NAME += item.TDL_SERVICE_NAME + "; ";
                                        }
                                        var serviceReq = _ServiceReqs.FirstOrDefault(o => o.ID == item.SERVICE_REQ_ID);
                                        group.serviceSplits.Add(new ServiceCLS() { SERVICE_NAME = item.TDL_SERVICE_NAME, INSTRUCTION_NOTE = sereServExt != null && !string.IsNullOrEmpty(sereServExt.INSTRUCTION_NOTE) ? sereServExt.INSTRUCTION_NOTE : null, USE_TIME = serviceReq != null ? serviceReq.USE_TIME : null, TDL_SERVICE_UNIT_ID = item.TDL_SERVICE_UNIT_ID, SERVICE_ID = item.SERVICE_ID, AMOUNT = item.AMOUNT, TDL_INTRUCTION_TIME = item.TDL_INTRUCTION_TIME });
                                        group.IsGoupService = true;
                                        group.TRACKING_ID = _tracking.ID;
                                        serviceName += item.TDL_SERVICE_NAME + "; ";
                                        group.AMOUNT = item.AMOUNT;
                                    }

                                    _ServiceCLSOrders.Add(group);
                                    _ServiceCLSSplitXNs.Add(group);
                                }
                            }
                            keyTamThan.Y_LENH += " -" + (serviceType != null ? serviceType.SERVICE_TYPE_NAME : "Không xác định") + " :" + serviceName + "\r\n";
                        }
                    }
                    else
                    {
                        var CLSGroupDate = sereServCLSOrderByTracking.GroupBy(o => o.TDL_INTRUCTION_DATE).Select(x => x.ToList()).ToList();
                        foreach (var ItemCLSDate in CLSGroupDate)
                        {
                            var CLSGroup = ItemCLSDate.GroupBy(p => p.TDL_SERVICE_TYPE_ID).Select(x => x.ToList()).ToList();

                            string ServiceTypeNameOld = "";

                            foreach (var itemGroups in CLSGroup)
                            {
                                string serviceName = "";
                                var serviceType = rdo._ServiceTypes.FirstOrDefault(p => p.ID == itemGroups[0].TDL_SERVICE_TYPE_ID);

                                string ServiceTypeName = (serviceType != null ? serviceType.SERVICE_TYPE_NAME : "Không xác định") + ": ";

                                var itemGroupAmount = itemGroups.GroupBy(o => o.AMOUNT).ToList();
                                foreach (var itemAmount in itemGroupAmount)
                                {
                                    ServiceCLS group = new ServiceCLS(itemGroups[0]);

                                    if (ServiceTypeName != ServiceTypeNameOld)
                                    {
                                        group.SERVICE_TYPE_NAME = (serviceType != null ? serviceType.SERVICE_TYPE_NAME : "Không xác định") + ": ";
                                        ServiceTypeNameOld = group.SERVICE_TYPE_NAME;
                                    }

                                    if (itemGroups[0].TDL_SERVICE_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__PT)
                                    {
                                        group.TYPE_ID = 1;
                                    }
                                    else if (itemGroups[0].TDL_SERVICE_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__TT)
                                    {
                                        foreach (var item in itemAmount)
                                        {
                                            ServiceCLS groupTT = new ServiceCLS(item);
                                            groupTT.TYPE_ID = 2;

                                            groupTT.SERVICE_TYPE_NAME = (serviceType != null ? serviceType.SERVICE_TYPE_NAME : "Không xác định") + ": ";

                                            var sereServExt = rdo._SereServExts.FirstOrDefault(p => p.SERE_SERV_ID == item.ID);
                                            if (sereServExt != null && !String.IsNullOrEmpty(sereServExt.INSTRUCTION_NOTE))
                                            {
                                                groupTT.SERVICE_NAME = "- " + item.TDL_SERVICE_NAME + ": " + sereServExt.INSTRUCTION_NOTE + "; ";
                                                groupTT.INSTRUCTION_NOTE = sereServExt.INSTRUCTION_NOTE;
                                            }
                                            else
                                            {
                                                groupTT.SERVICE_NAME = "- " + item.TDL_SERVICE_NAME + "; ";
                                            }
                                            groupTT.TRACKING_ID = _tracking.ID;
                                            serviceName += item.TDL_SERVICE_NAME + "; ";
                                            groupTT.AMOUNT = item.AMOUNT;
                                            _ServiceCLSOrders.Add(groupTT);

                                            ServiceCLS groupTT_Split = new ServiceCLS(groupTT);
                                            if (sereServExt != null && !String.IsNullOrEmpty(sereServExt.INSTRUCTION_NOTE))
                                            {
                                                groupTT_Split.SERVICE_NAME = item.TDL_SERVICE_NAME + ": " + sereServExt.INSTRUCTION_NOTE;
                                            }
                                            else
                                            {
                                                groupTT_Split.SERVICE_NAME = item.TDL_SERVICE_NAME;
                                            }
                                            _ServiceCLSSplitXNs.Add(groupTT_Split);
                                        }
                                    }
                                    else if (itemGroups[0].TDL_SERVICE_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__XN)
                                    {
                                        foreach (var item in itemAmount)
                                        {
                                            var service = rdo._HisServiceViews.FirstOrDefault(o => o.ID == item.SERVICE_ID) ?? null;

                                            ServiceCLS groupXN = new ServiceCLS(item);
                                            if (service != null && service.TEST_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_TEST_TYPE.ID__HH)
                                            {
                                                groupXN.TYPE_ID = 3;
                                            }
                                            else if (service != null && service.TEST_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_TEST_TYPE.ID__SH)
                                            {
                                                groupXN.TYPE_ID = 4;
                                            }
                                            else if (service != null && service.TEST_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_TEST_TYPE.ID__NT)
                                            {
                                                groupXN.TYPE_ID = 5;
                                            }
                                            else if (service != null && service.TEST_TYPE_ID == 9) // xét nghiệm phân
                                            {
                                                groupXN.TYPE_ID = 6;
                                            }
                                            else if (service != null && service.TEST_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_TEST_TYPE.ID__VS)
                                            {
                                                groupXN.TYPE_ID = 7;
                                            }
                                            else
                                            {
                                                groupXN.TYPE_ID = 8;
                                            }

                                            groupXN.TEST_TYPE_ID = service != null ? service.TEST_TYPE_ID : null;
                                            groupXN.TEST_TYPE_CODE = service != null ? service.TEST_TYPE_CODE : null;
                                            groupXN.TEST_TYPE_NAME = service != null ? service.TEST_TYPE_NAME : null;

                                            groupXN.SERVICE_TYPE_NAME = (serviceType != null ? serviceType.SERVICE_TYPE_NAME : "Không xác định") + ": ";


                                            var sereServExt = rdo._SereServExts.FirstOrDefault(p => p.SERE_SERV_ID == item.ID);
                                            if (sereServExt != null && !String.IsNullOrEmpty(sereServExt.INSTRUCTION_NOTE))
                                            {
                                                groupXN.SERVICE_NAME = "- " + item.TDL_SERVICE_NAME + ": " + sereServExt.INSTRUCTION_NOTE + "; ";
                                                groupXN.INSTRUCTION_NOTE = sereServExt.INSTRUCTION_NOTE;
                                            }
                                            else
                                            {
                                                groupXN.SERVICE_NAME = "- " + item.TDL_SERVICE_NAME + "; ";
                                            }
                                            groupXN.TRACKING_ID = _tracking.ID;
                                            serviceName += item.TDL_SERVICE_NAME + "; ";
                                            groupXN.AMOUNT = item.AMOUNT;
                                            _ServiceCLSOrders.Add(groupXN);

                                            ServiceCLS groupXN_Split = new ServiceCLS(groupXN);
                                            if (sereServExt != null && !String.IsNullOrEmpty(sereServExt.INSTRUCTION_NOTE))
                                            {
                                                groupXN_Split.SERVICE_NAME = item.TDL_SERVICE_NAME + ": " + sereServExt.INSTRUCTION_NOTE;
                                            }
                                            else
                                            {
                                                groupXN_Split.SERVICE_NAME = item.TDL_SERVICE_NAME;
                                            }
                                            _ServiceCLSSplitXNs.Add(groupXN_Split);
                                        }
                                    }
                                    else if (itemGroups[0].TDL_SERVICE_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__CDHA)
                                    {
                                        group.TYPE_ID = 9;
                                    }
                                    else if (itemGroups[0].TDL_SERVICE_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__SA)
                                    {
                                        group.TYPE_ID = 10;
                                    }
                                    else if (itemGroups[0].TDL_SERVICE_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__NS)
                                    {
                                        group.TYPE_ID = 11;
                                    }
                                    else if (itemGroups[0].TDL_SERVICE_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__TDCN)
                                    {
                                        group.TYPE_ID = 12;
                                    }
                                    else if (itemGroups[0].TDL_SERVICE_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__G)
                                    {
                                        foreach (var item in itemAmount)
                                        {
                                            ServiceCLS groupG = new ServiceCLS(item);
                                            groupG.TYPE_ID = 13;

                                            groupG.SERVICE_TYPE_NAME = (serviceType != null ? serviceType.SERVICE_TYPE_NAME : "Không xác định") + ": ";

                                            var sereServExt = rdo._SereServExts.FirstOrDefault(p => p.SERE_SERV_ID == item.ID);
                                            if (sereServExt != null && !String.IsNullOrEmpty(sereServExt.INSTRUCTION_NOTE))
                                            {
                                                groupG.SERVICE_NAME = "- " + item.TDL_SERVICE_NAME + ": " + sereServExt.INSTRUCTION_NOTE + "; ";
                                                groupG.INSTRUCTION_NOTE = sereServExt.INSTRUCTION_NOTE;
                                            }
                                            else
                                            {
                                                groupG.SERVICE_NAME = "- " + item.TDL_SERVICE_NAME + "; ";
                                            }
                                            groupG.TRACKING_ID = _tracking.ID;
                                            serviceName += item.TDL_SERVICE_NAME + "; ";
                                            groupG.AMOUNT = item.AMOUNT;
                                            _ServiceCLSOrders.Add(groupG);

                                            ServiceCLS groupG_Split = new ServiceCLS(item);
                                            if (sereServExt != null && !String.IsNullOrEmpty(sereServExt.INSTRUCTION_NOTE))
                                            {
                                                groupG_Split.SERVICE_NAME = item.TDL_SERVICE_NAME + ": " + sereServExt.INSTRUCTION_NOTE;
                                            }
                                            else
                                            {
                                                groupG_Split.SERVICE_NAME = item.TDL_SERVICE_NAME;
                                            }

                                            _ServiceCLSSplitXNs.Add(groupG_Split);
                                        }
                                    }

                                    if (itemGroups[0].TDL_SERVICE_TYPE_ID != IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__TT && itemGroups[0].TDL_SERVICE_TYPE_ID != IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__G && itemGroups[0].TDL_SERVICE_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__XN)
                                    {
                                        foreach (var item in itemAmount)
                                        {
                                            var sereServExt = rdo._SereServExts.FirstOrDefault(p => p.SERE_SERV_ID == item.ID);
                                            if (sereServExt != null && !String.IsNullOrEmpty(sereServExt.INSTRUCTION_NOTE))
                                            {
                                                group.SERVICE_NAME += item.TDL_SERVICE_NAME + ": " + sereServExt.INSTRUCTION_NOTE + "; ";
                                                group.INSTRUCTION_NOTE = sereServExt.INSTRUCTION_NOTE;
                                            }
                                            else
                                            {
                                                group.SERVICE_NAME += item.TDL_SERVICE_NAME + "; ";
                                            }
                                            var serviceReq = _ServiceReqs.FirstOrDefault(o => o.ID == item.SERVICE_REQ_ID);
                                            group.serviceSplits.Add(new ServiceCLS() { SERVICE_NAME = item.TDL_SERVICE_NAME, INSTRUCTION_NOTE = sereServExt != null && !string.IsNullOrEmpty(sereServExt.INSTRUCTION_NOTE) ? sereServExt.INSTRUCTION_NOTE : null, USE_TIME = serviceReq != null ? serviceReq.USE_TIME : null, TDL_SERVICE_UNIT_ID = item.TDL_SERVICE_UNIT_ID, SERVICE_ID = item.SERVICE_ID, AMOUNT = item.AMOUNT, TDL_INTRUCTION_TIME = item.TDL_INTRUCTION_TIME });
                                            group.IsGoupService = true;
                                            group.TRACKING_ID = _tracking.ID;
                                            serviceName += item.TDL_SERVICE_NAME + "; ";
                                            group.AMOUNT = item.AMOUNT;
                                        }

                                        _ServiceCLSOrders.Add(group);
                                        _ServiceCLSSplitXNs.Add(group);
                                    }
                                }
                                keyTamThan.Y_LENH += " -" + (serviceType != null ? serviceType.SERVICE_TYPE_NAME : "Không xác định") + " :" + serviceName + "\r\n";
                            }
                        }
                    }
                    _ServiceCLSOrders = _ServiceCLSOrders.OrderBy(o => o.TYPE_ID).ToList();
                }
                else
                {
                    ServiceCLS group = new ServiceCLS();
                    group.TRACKING_ID = _tracking.ID;
                    _ServiceCLSOrders.Add(group);
                    _ServiceCLSSplitXNs.Add(group);
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void Bloods()
        {
            try
            {
                ServiceReqMetys();
                ServiceReqMatys();
                List<HIS_SERE_SERV> bloodByTracking = new List<HIS_SERE_SERV>();
                List<HIS_SERE_SERV> examByTracking = new List<HIS_SERE_SERV>();
                List<HIS_SERE_SERV> TTByTracking = new List<HIS_SERE_SERV>();
                if (_ServiceReqs != null && _ServiceReqs.Count > 0)
                {
                    foreach (var item in _ServiceReqs)
                    {
                        if (rdo._DicSereServs.ContainsKey(item.ID))
                        {
                            bloodByTracking.AddRange(
                                rdo._DicSereServs[item.ID].Where(p => p.TDL_SERVICE_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__MAU).ToList());
                            examByTracking.AddRange(
                                rdo._DicSereServs[item.ID].Where(p => p.TDL_SERVICE_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__KH).ToList());
                            TTByTracking.AddRange(
                                rdo._DicSereServs[item.ID].Where(p => p.TDL_SERVICE_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__TT).ToList());
                        }
                    }
                    if (rdo._ExpMestBltyReq2 != null && rdo._ExpMestBltyReq2.Count > 0)
                    {
                        foreach (var item in rdo._ExpMestBltyReq2)
                        {
                            if (_Bloods == null || _Bloods.Count <= 0 || !_Bloods.Select(o => o.ID).Contains(item.ID))
                            {
                                ServiceCLS BltyReq2 = new ServiceCLS(item);
                                _Bloods.Add(BltyReq2);
                            }
                        }
                    }
                    else
                    {
                        if (bloodByTracking != null && bloodByTracking.Count > 0)
                        {
                            if (bloodByTracking.Select(o => o.TDL_INTRUCTION_DATE).Distinct().Count() == 1)
                            {
                                var bloodGroups = bloodByTracking.GroupBy(p => p.BLOOD_ID).Select(x => x.ToList()).ToList();
                                foreach (var itemGroups in bloodGroups)
                                {
                                    if (_Bloods == null || _Bloods.Count <= 0 || !_Bloods.Select(o => o.ID).Contains(itemGroups[0].ID))
                                    {
                                        ServiceCLS group = new ServiceCLS(itemGroups[0]);
                                        group.AMOUNT = itemGroups.Sum(p => p.AMOUNT);
                                        group.TRACKING_ID = _tracking.ID;
                                        _Bloods.Add(group);
                                    }
                                }
                            }
                            else
                            {
                                var bloodGroupDate = bloodByTracking.GroupBy(p => p.TDL_INTRUCTION_DATE).Select(x => x.ToList()).ToList();

                                foreach (var itemBloodDate in bloodGroupDate)
                                {
                                    //var bloodGroups = bloodByTracking.GroupBy(p => p.BLOOD_ID).Select(x => x.ToList()).ToList();
                                    var bloodGroups = itemBloodDate.GroupBy(p => p.BLOOD_ID).Select(x => x.ToList()).ToList();

                                    foreach (var itemGroups in bloodGroups)
                                    {
                                        if (_Bloods == null || _Bloods.Count <= 0 || !_Bloods.Select(o => o.ID).Contains(itemGroups[0].ID))
                                        {
                                            ServiceCLS group = new ServiceCLS(itemGroups[0]);
                                            group.AMOUNT = itemGroups.Sum(p => p.AMOUNT);
                                            group.TRACKING_ID = _tracking.ID;
                                            _Bloods.Add(group);
                                        }
                                    }
                                }
                            }
                        }
                    }

                    if (examByTracking != null && examByTracking.Count > 0)
                    {
                        if (examByTracking.Select(o => o.TDL_INTRUCTION_DATE).Distinct().Count() == 1)
                        {
                            var examGroups = examByTracking.GroupBy(p => p.SERVICE_ID).Select(x => x.ToList()).ToList();
                            foreach (var itemGroups in examGroups)
                            {
                                ServiceCLS group = new ServiceCLS(itemGroups[0]);
                                group.AMOUNT = itemGroups.Sum(p => p.AMOUNT);
                                group.TRACKING_ID = _tracking.ID;
                                _ExamServices.Add(group);
                            }
                        }
                        else
                        {
                            var examGroupsDate = examByTracking.GroupBy(p => p.TDL_INTRUCTION_DATE).Select(x => x.ToList()).ToList();
                            foreach (var itemExamDate in examGroupsDate)
                            {
                                //var examGroups = examByTracking.GroupBy(p => p.SERVICE_ID).Select(x => x.ToList()).ToList();
                                var examGroups = itemExamDate.GroupBy(p => p.SERVICE_ID).Select(x => x.ToList()).ToList();
                                foreach (var itemGroups in examGroups)
                                {
                                    ServiceCLS group = new ServiceCLS(itemGroups[0]);
                                    group.AMOUNT = itemGroups.Sum(p => p.AMOUNT);
                                    group.TRACKING_ID = _tracking.ID;
                                    _ExamServices.Add(group);
                                }
                            }
                        }
                    }
                    if (TTByTracking != null && TTByTracking.Count > 0)
                    {
                        var TTByTrackingGroup = TTByTracking.GroupBy(p => p.TDL_INTRUCTION_DATE).Select(x => x.ToList()).ToList();

                        foreach (var itemGroup in TTByTrackingGroup)
                        {
                            foreach (var item in itemGroup)
                            {
                                ServiceCLS group = new ServiceCLS(item);
                                group.AMOUNT = item.AMOUNT;
                                group.TRACKING_ID = _tracking.ID;
                                var intruc = rdo._SereServExts.FirstOrDefault(p => p.SERE_SERV_ID == item.ID);
                                if (intruc != null)
                                {
                                    group.INSTRUCTION_NOTE = intruc.INSTRUCTION_NOTE;
                                }
                                var numOrderServiceType = rdo._ServiceTypes.FirstOrDefault(o => o.ID == item.TDL_SERVICE_TYPE_ID);
                                if (numOrderServiceType != null)
                                {
                                    group.NUM_ORDER_SERVICE_TYPE = numOrderServiceType.NUM_ORDER;
                                    group.SERVICE_TYPE_NAME = numOrderServiceType.SERVICE_TYPE_NAME;
                                }
                                var serviceReq = _ServiceReqs.FirstOrDefault(o => o.ID == item.SERVICE_REQ_ID);
                                group.USE_TIME = serviceReq != null ? serviceReq.USE_TIME : null;
                                _TTServices.Add(group);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private void MediMateTH()
        {
            try
            {
                if (rdo._MobaImpMests != null && rdo._MobaImpMests.Count > 0)
                {
                    List<V_HIS_IMP_MEST_2> lstImpMest2 = new List<V_HIS_IMP_MEST_2>();
                    List<HIS_SERVICE_REQ> LstserviceReqAll = new List<HIS_SERVICE_REQ>();

                    var MobaImpMestByTrackings = rdo._MobaImpMests.Where(o => o.TRACKING_ID == this._tracking.ID).ToList();

                    List<string> lstServiceReqCode = new List<string>();
                    List<string> serviceReqCodes = new List<string>();

                    if (MobaImpMestByTrackings != null && MobaImpMestByTrackings.Count > 0)
                    {
                        lstImpMest2.AddRange(MobaImpMestByTrackings);
                        var MobaImpMestReqCode = MobaImpMestByTrackings.Select(o => o.TDL_SERVICE_REQ_CODE).ToList();
                        var ServiceReqs = rdo._DicServiceReqs.Values.Where(p => MobaImpMestReqCode.Contains(p.SERVICE_REQ_CODE)).ToList();

                        if (ServiceReqs != null && ServiceReqs.Count > 0)
                        {
                            lstServiceReqCode = ServiceReqs.Select(o => o.SERVICE_REQ_CODE).ToList();
                            LstserviceReqAll.AddRange(ServiceReqs);
                        }
                    }

                    var LstserviceReq = rdo._DicServiceReqs.Values.Where(p => p.TRACKING_ID == this._tracking.ID).ToList();

                    if ((lstServiceReqCode != null && lstServiceReqCode.Count > 0) || (LstserviceReq != null && LstserviceReq.Count > 0))
                    {
                        LstserviceReq = LstserviceReq.Where(p => !lstServiceReqCode.Contains(p.SERVICE_REQ_CODE)).ToList();
                        LstserviceReqAll.AddRange(LstserviceReq);
                        serviceReqCodes = LstserviceReq.Select(o => o.SERVICE_REQ_CODE).ToList();
                    }

                    if (serviceReqCodes != null && serviceReqCodes.Count > 0)
                    {
                        var _ImpMestMedicineADOByTrackings = rdo._MobaImpMests.Where(o => serviceReqCodes.Contains(o.TDL_SERVICE_REQ_CODE) && o.TRACKING_ID == null).ToList();

                        if (_ImpMestMedicineADOByTrackings != null && _ImpMestMedicineADOByTrackings.Count > 0)
                        {
                            lstImpMest2.AddRange(_ImpMestMedicineADOByTrackings);
                        }
                    }

                    if (lstImpMest2 != null && lstImpMest2.Count > 0)
                    {
                        foreach (var medi_TL in lstImpMest2)
                        {
                            var serviceReq = LstserviceReqAll.FirstOrDefault(o => o.SERVICE_REQ_CODE == medi_TL.TDL_SERVICE_REQ_CODE);
                            //THUOC
                            if (rdo._ImpMestMedicines_TL != null && rdo._ImpMestMedicines_TL.Count > 0)
                            {
                                var Medicines_TL = rdo._ImpMestMedicines_TL.Where(o => o.IMP_MEST_ID == medi_TL.ID).ToList();
                                if (Medicines_TL != null && Medicines_TL.Count > 0)
                                {
                                    var dataGroups = Medicines_TL.GroupBy(p => p.MEDICINE_TYPE_ID).Select(p => p.ToList()).ToList();
                                    foreach (var MediTL in dataGroups)
                                    {
                                        ImpMestMedicineADO ado = new ImpMestMedicineADO(MediTL[0], serviceReq);
                                        ado.AMOUNT = MediTL.Sum(p => p.AMOUNT);
                                        ado.TRACKING_ID = this._tracking.ID; ;
                                        this._ImpMestMedicineADOs.Add(ado);
                                    }
                                }
                            }
                            //VT
                            if (rdo._ImpMestMaterial_TL != null && rdo._ImpMestMaterial_TL.Count > 0)
                            {
                                var Material_TL = rdo._ImpMestMaterial_TL.Where(o => o.IMP_MEST_ID == medi_TL.ID).ToList();
                                if (Material_TL != null && Material_TL.Count > 0)
                                {
                                    var dataGroups = Material_TL.GroupBy(p => p.MATERIAL_TYPE_ID).Select(p => p.ToList()).ToList();
                                    foreach (var mateTL in dataGroups)
                                    {
                                        ImpMestMaterialADO ado = new ImpMestMaterialADO(mateTL[0], serviceReq);
                                        ado.AMOUNT = mateTL.Sum(p => p.AMOUNT);
                                        ado.TRACKING_ID = this._tracking.ID; ;
                                        this._ImpMestMaterialADOs.Add(ado);
                                    }
                                }
                            }
                            //MAU
                            if (rdo._ImpMestBlood_TL != null && rdo._ImpMestBlood_TL.Count > 0)
                            {
                                var Blood_TL = rdo._ImpMestBlood_TL.Where(o => o.IMP_MEST_ID == medi_TL.ID).ToList();
                                if (Blood_TL != null && Blood_TL.Count > 0)
                                {
                                    var dataGroups = Blood_TL.GroupBy(p => p.BLOOD_TYPE_ID).Select(p => p.ToList()).ToList();
                                    foreach (var bloodTL in dataGroups)
                                    {
                                        ImpMestBloodADO ado = new ImpMestBloodADO(bloodTL[0], serviceReq);
                                        ado.VOLUME = bloodTL.Sum(p => p.VOLUME);
                                        ado.TRACKING_ID = this._tracking.ID; ;
                                        this._ImpMestBloodADOs.Add(ado);
                                    }
                                }
                            }
                        }
                    }
                }

                if (this._ImpMestMedicineADOs != null && _ImpMestMedicineADOs.Count > 0)
                {
                    var ImpMestMedicineADO_G = this._ImpMestMedicineADOs.GroupBy(p => p.TRACKING_ID).ToList();

                    foreach (var iGroup in ImpMestMedicineADO_G)
                    {
                        var iGroup_S = iGroup.OrderBy(p => p.USE_TIME ?? 99999999999999).ThenBy(o => o.INTRUCTION_TIME).ToList();
                        long? IntructionTime = 0;
                        long? UseTime = null;

                        foreach (var item in iGroup_S)
                        {
                            if (UseTime != item.USE_TIME)
                            {
                                UseTime = item.USE_TIME;
                            }
                            else
                            {
                                item.USE_TIME = null;
                            }

                            if (IntructionTime != item.INTRUCTION_TIME)
                            {
                                IntructionTime = item.INTRUCTION_TIME;
                            }
                            else
                            {
                                item.INTRUCTION_TIME = null;
                            }
                        }
                    }
                }

                if (this._ImpMestMaterialADOs != null && _ImpMestMaterialADOs.Count > 0)
                {
                    var ImpMestMaterialADOs_G = this._ImpMestMaterialADOs.GroupBy(p => p.TRACKING_ID);

                    foreach (var iGroup in ImpMestMaterialADOs_G)
                    {
                        var iGroup_S = iGroup.OrderBy(p => p.USE_TIME ?? 99999999999999).ThenBy(o => o.INTRUCTION_TIME).ToList();
                        long? IntructionTime = 0;
                        long? UseTime = null;
                        foreach (var item in iGroup_S)
                        {
                            if (UseTime != item.USE_TIME)
                            {
                                UseTime = item.USE_TIME;
                            }
                            else
                            {
                                item.USE_TIME = null;
                            }

                            if (IntructionTime != item.INTRUCTION_TIME)
                            {
                                IntructionTime = item.INTRUCTION_TIME;
                            }
                            else
                            {
                                item.INTRUCTION_TIME = null;
                            }
                        }
                    }
                }

                if (this._ImpMestBloodADOs != null && _ImpMestBloodADOs.Count > 0)
                {
                    var ImpMestBloodADOs_G = this._ImpMestBloodADOs.GroupBy(p => p.TRACKING_ID);

                    foreach (var iGroup in ImpMestBloodADOs_G)
                    {
                        var iGroup_S = iGroup.OrderBy(o => o.INTRUCTION_TIME ?? 99999999999999).ToList();
                        long? IntructionTime = 0;
                        foreach (var item in iGroup_S)
                        {
                            if (IntructionTime != item.INTRUCTION_TIME)
                            {
                                IntructionTime = item.INTRUCTION_TIME;
                            }
                            else
                            {
                                item.INTRUCTION_TIME = null;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        public static string ToRoman(int number)
        {
            if ((number < 0) || (number > 3999)) throw new ArgumentOutOfRangeException("insert value betwheen 1 and 3999");
            if (number < 1) return string.Empty;
            if (number >= 1000) return "M" + ToRoman(number - 1000);
            if (number >= 900) return "CM" + ToRoman(number - 900);
            if (number >= 500) return "D" + ToRoman(number - 500);
            if (number >= 400) return "CD" + ToRoman(number - 400);
            if (number >= 100) return "C" + ToRoman(number - 100);
            if (number >= 90) return "XC" + ToRoman(number - 90);
            if (number >= 50) return "L" + ToRoman(number - 50);
            if (number >= 40) return "XL" + ToRoman(number - 40);
            if (number >= 10) return "X" + ToRoman(number - 10);
            if (number >= 9) return "IX" + ToRoman(number - 9);
            if (number >= 5) return "V" + ToRoman(number - 5);
            if (number >= 4) return "IV" + ToRoman(number - 4);
            if (number >= 1) return "I" + ToRoman(number - 1);
            throw new ArgumentOutOfRangeException("something bad happened");
        }

        internal void SetBarcodeKey()
        {
            try
            {
                Inventec.Common.BarcodeLib.Barcode barcodePatientCode = new Inventec.Common.BarcodeLib.Barcode(rdo._Treatment.TDL_PATIENT_CODE);
                barcodePatientCode.Alignment = Inventec.Common.BarcodeLib.AlignmentPositions.CENTER;
                barcodePatientCode.Width = 120;
                barcodePatientCode.Height = 40;
                barcodePatientCode.RotateFlipType = RotateFlipType.Rotate180FlipXY;
                barcodePatientCode.LabelPosition = Inventec.Common.BarcodeLib.LabelPositions.BOTTOMCENTER;
                barcodePatientCode.EncodedType = Inventec.Common.BarcodeLib.TYPE.CODE128;
                barcodePatientCode.IncludeLabel = true;

                dicImage.Add(Mps000062ExtendSingleKey.BARCODE_PATIENT_CODE_STR, barcodePatientCode);

                Inventec.Common.BarcodeLib.Barcode barcodeTreatment = new Inventec.Common.BarcodeLib.Barcode(rdo._Treatment.TREATMENT_CODE);
                barcodeTreatment.Alignment = Inventec.Common.BarcodeLib.AlignmentPositions.CENTER;
                barcodeTreatment.Width = 120;
                barcodeTreatment.Height = 40;
                barcodeTreatment.RotateFlipType = RotateFlipType.Rotate180FlipXY;
                barcodeTreatment.LabelPosition = Inventec.Common.BarcodeLib.LabelPositions.BOTTOMCENTER;
                barcodeTreatment.EncodedType = Inventec.Common.BarcodeLib.TYPE.CODE128;
                barcodeTreatment.IncludeLabel = true;

                dicImage.Add(Mps000062ExtendSingleKey.BARCODE_TREATMENT_CODE_STR, barcodeTreatment);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        /// <summary>
        /// Ham xu ly du lieu da qua xu ly
        /// Tao ra cac doi tuong du lieu xu dung trong thu vien xu ly file excel
        /// </summary>
        /// <returns></returns>
        public override bool ProcessData()
        {
            bool result = false;
            try
            {
                Inventec.Common.Logging.LogSystem.Debug("Mps000062 ------ ProcessData----1");

                //Noi toc do truyen vao Huong dan su dung. Phai chay TRUOC moi buoc gom nhom/ghep chuoi
                //va chi chay 1 lan duy nhat - xem chu thich cua AppendSpeedToTutorial.
                AppendSpeedToTutorial();

                //ghi đè PrintLogData và UniqueCodeData
                ProcessPrintLogData();
                //lấy số lần in
                SetNumOrderKey(GetNumOrderPrint(ProcessUniqueCodeData()));

                SetDataExpMestADO();
                CheckSTTByMedicineGroup();
                CheckSTTMedicineOutStock();
                CheckSTTByActive();

                ProcessorDataPrint();

                SetBarcodeKey();

                SetSingleKey();

                SetImageKey();

                if (_RemedyCountADOs != null && _RemedyCountADOs.Count > 0)
                {
                    _RemedyCountADOs = _RemedyCountADOs.OrderBy(o => o.PRESCRIPTION_TYPE_ID).ToList();
                }

                long? PreviousUseDay = null;

                long count = 0;

                if (_ExpMestMetyReqADOsV2 != null
                    && _ExpMestMetyReqADOsV2.Count > 0
                    && rdo._WorkPlaceSDO.IsShowMedicineLine)
                {
                    this._ExpMestMetyReqADOCommons = new List<ExpMestMetyReqADO>();
                    this._ExpMestMetyReqADOCommonsMix = new List<ExpMestMetyReqADO>();
                    this._ExpMestMetyReqADOCommons_Merge = new List<ExpMestMetyReqADO>();
                    List<ExpMestMetyReqADO> orderADO = new List<ExpMestMetyReqADO>();
                    orderADO.AddRange(this._ExpMestMetyReqADOsV2);

                    var orderADO1 = orderADO.GroupBy(o => o.TDL_MEDICINE_TYPE_ID);
                    foreach (var item in orderADO1)
                    {
                        var item1 = item.OrderByDescending(o => o.PREVIOUS_USING_COUNT).ToList();
                        PreviousUseDay = item1.FirstOrDefault().PREVIOUS_USING_COUNT != null ? item1.FirstOrDefault().PREVIOUS_USING_COUNT : 0;

                        foreach (var item2 in item)
                        {
                            count = 0;
                            PreviousUseDay = null;
                            List<HIS_EXP_MEST_MEDICINE> lstCheck = new List<HIS_EXP_MEST_MEDICINE>();

                            if (item2.PREVIOUS_USING_COUNT != null)
                            {
                                PreviousUseDay = item2.PREVIOUS_USING_COUNT;
                            }

                            if (ServiceReq != null)
                            {
                                var CountServideReq = ServiceReq.Where(o => o.INTRUCTION_TIME <= item2.INTRUCTION_TIME).Select(o => o.ID).ToList();
                                if (CountServideReq != null && CountServideReq.Count > 0)
                                {
                                    foreach (var itemDem in CountServideReq)
                                    {
                                        var check = _ExpMestMedicinesAll.Where(o => o.TDL_MEDICINE_TYPE_ID == item2.TDL_MEDICINE_TYPE_ID && o.TDL_TREATMENT_ID == rdo._Treatment.ID && o.TDL_SERVICE_REQ_ID == itemDem).ToList();

                                        count += check.Count();

                                        if (PreviousUseDay == null)
                                        {
                                            if (check != null && check.Count > 0)
                                            {
                                                lstCheck.AddRange(check);
                                            }
                                        }
                                    }
                                }
                            }

                            if (PreviousUseDay == null && lstCheck != null && lstCheck.Count > 0)
                            {
                                var Check1 = lstCheck.Where(o => o.PREVIOUS_USING_COUNT != null).OrderByDescending(o => o.PREVIOUS_USING_COUNT).ToList();
                                if (Check1 != null && Check1.Count > 0)
                                {
                                    PreviousUseDay = Check1.FirstOrDefault().PREVIOUS_USING_COUNT != null ? Check1.FirstOrDefault().PREVIOUS_USING_COUNT : 0;
                                }
                            }

                            PreviousUseDay = PreviousUseDay != null ? PreviousUseDay : 0;

                            item2.USING_COUNT_NUMBER = PreviousUseDay + count;
                        }

                        #region đếm số lần sử dụng thuốc "trong ngày"

                        var OrderNumByType = item.GroupBy(o => o.NUMBER_BY_TYPE).Select(p => p.ToList()).ToList();

                        foreach (var iGroup in OrderNumByType)
                        {
                            for (int i = 0; i < iGroup.Count; i++)
                            {
                                if (iGroup[i].NUMBER_BY_TYPE > 0)
                                {
                                    string NumberOfUseInDay = "";
                                    if (i == 0)
                                    {
                                        NumberOfUseInDay = iGroup[i].NUMBER_BY_TYPE.ToString();
                                    }
                                    else
                                    {
                                        NumberOfUseInDay = iGroup[i].NUMBER_BY_TYPE.ToString() + "." + i.ToString();
                                    }

                                    iGroup[i].NUMBER_OF_USE_IN_DAY = NumberOfUseInDay;

                                    this._ExpMestMetyReqADOsV2.FirstOrDefault(o => o.ID == iGroup[i].ID).NUMBER_OF_USE_IN_DAY = iGroup[i].NUMBER_OF_USE_IN_DAY;
                                }
                            }
                        }

                        #endregion
                    }

                    List<long> IDS = new List<long>();
                    var groupADO1 = orderADO.OrderBy(p => p.INTRUCTION_TIME).ThenBy(o => o.USE_TIME).ThenBy(n => n.ID).GroupBy(o => o.MEDICINE_USE_FORM_ID).ToList();

                    foreach (var itemADO2 in groupADO1)
                    {
                        var groupADO2 = itemADO2.OrderBy(p => p.INTRUCTION_TIME).ThenBy(o => o.USE_TIME).ThenBy(n => n.ID).GroupBy(o => o.ACTIVE_INGR_BHYT_CODE);

                        foreach (var itemADO3 in groupADO2)
                        {
                            long dem = 0;
                            foreach (var itemADO4 in itemADO3)
                            {
                                if (itemADO4.IS_NUMBERED_TRACKING == 1 && !IDS.Contains(itemADO4.ID))
                                {
                                    dem++;
                                    itemADO4.NUMBER_USE_AND_ACTIVE = dem;
                                }
                                IDS.Add(itemADO4.ID);
                            }
                        }
                    }

                    foreach (var item in this._ExpMestMetyReqADOsV2)
                    {
                        var lstcheck = orderADO.FirstOrDefault(o => o.ID == item.ID);

                        if (lstcheck != null)
                        {
                            item.USING_COUNT_NUMBER = lstcheck.USING_COUNT_NUMBER;

                            if (item.IS_NUMBERED_TRACKING == 1 && item.IS_NOT_TREATMENT_DAY_COUNT != 1)
                            {
                                item.NUMBER_USE_AND_ACTIVE = lstcheck.NUMBER_USE_AND_ACTIVE;
                            }
                            else
                            {
                                item.NUMBER_USE_AND_ACTIVE = null;
                            }
                        }
                    }

                    var dataMedicine = this._ExpMestMetyReqADOsV2.Where(p => (p.USE_TIME <= p.INTRUCTION_DATE || p.USE_TIME == null) && p.USED_FOR_TRACKING_ID == null).OrderBy(o => o.INTRUCTION_DATE).ToList();

                    this.DataMedicine_Merge(dataMedicine, this._ExpMestMetyReqADOCommons_Merge);

                    //this._ExpMestMetyReqADOsV2 = this._ExpMestMetyReqADOsV2.OrderBy(o => o.INTRUCTION_DATE).ToList();
                    var _ExpMestMetyReqADOsV2NoMix = this._ExpMestMetyReqADOsV2.Where(p => p.MIXED_INFUSION == null && (p.USE_TIME <= p.INTRUCTION_DATE || p.USE_TIME == null) && p.USED_FOR_TRACKING_ID == null).OrderBy(o => o.INTRUCTION_DATE).ToList();
                    var _ExpMestMetyReqADOsV2Mix = this._ExpMestMetyReqADOsV2.Where(p => p.MIXED_INFUSION != null && (p.USE_TIME <= p.INTRUCTION_DATE || p.USE_TIME == null) && p.USED_FOR_TRACKING_ID == null).OrderBy(o => o.INTRUCTION_DATE).ToList();

                    var dataGroupsIntructionNoMix = _ExpMestMetyReqADOsV2NoMix.GroupBy(o => o.INTRUCTION_DATE).Select(o => o.ToList()).ToList();
                    var dataGroupsIntructionMix = _ExpMestMetyReqADOsV2Mix.GroupBy(o => o.INTRUCTION_DATE).Select(o => o.ToList()).ToList();

                    foreach (var itemIn in dataGroupsIntructionNoMix)
                    {
                        if (rdo._WorkPlaceSDO.IsOrderByType == 2)
                        {
                            List<ExpMestMetyReqADO> _dataNews1 = new List<ExpMestMetyReqADO>();
                            var itemOrder = itemIn.OrderByDescending(p => p.MEDICINE_GROUP_NUM_ORDER).ToList();
                            var dataGroups = itemOrder.GroupBy(p => p.MEDICINE_GROUP_NUM_ORDER).Select(p => p.ToList()).ToList();
                            foreach (var itemGr in dataGroups)
                            {
                                var dtGroups = itemGr.OrderByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();
                                _dataNews1.AddRange(dtGroups);
                            }

                            _ExpMestMetyReqADOCommons.AddRange(_dataNews1);
                        }
                        else if (rdo._WorkPlaceSDO.IsOrderByType == 1)
                        {
                            this._ExpMestMetyReqADOCommons.AddRange(itemIn.OrderByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(p => p.NUMBER_H_N).ThenBy(p => p.USING_COUNT_NUMBER).ToList());

                        }
                        else if (rdo._WorkPlaceSDO.IsOrderByType == 0)
                        {
                            this._ExpMestMetyReqADOCommons.AddRange(itemIn.OrderBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(q => q.ID).ThenBy(p => p.NUMBER_H_N).ThenBy(n => n.USING_COUNT_NUMBER).ToList());
                        }
                        else if (rdo._WorkPlaceSDO.IsOrderByType == 3)
                        {
                            this._ExpMestMetyReqADOCommons.AddRange(itemIn.OrderBy(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(p => p.NUMBER_H_N).ThenBy(n => n.USING_COUNT_NUMBER).ToList());

                        }
                        else if (rdo._WorkPlaceSDO.IsOrderByType == 4)
                        {
                            this._ExpMestMetyReqADOCommons.AddRange(ProcessSortListExpMestMetyReq(itemIn));
                        }
                    }

                    //Thuốc pha truyền
                    foreach (var itemIn in dataGroupsIntructionMix)
                    {
                        if (rdo._WorkPlaceSDO.IsOrderByType == 2)
                        {
                            var itemIsMixedMains = itemIn.OrderBy(i => i.EXP_MEST_ID).OrderBy(n => n.IS_MIXED_MAIN ?? 999999).OrderByDescending(p => p.MEDICINE_GROUP_NUM_ORDER).ThenByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();

                            foreach (var itemIsMixed in itemIsMixedMains)
                            {
                                this._ExpMestMetyReqADOCommonsMix.Add(itemIsMixed);

                                var childMixed = itemIn.Where(o => o.EXP_MEST_ID == itemIsMixed.EXP_MEST_ID && o.IS_MIXED_MAIN != 1 && o.MIXED_INFUSION == itemIsMixed.MIXED_INFUSION).OrderByDescending(p => p.MEDICINE_GROUP_NUM_ORDER).ThenByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();

                                this._ExpMestMetyReqADOCommonsMix.AddRange(childMixed);
                            }

                        }
                        else if (rdo._WorkPlaceSDO.IsOrderByType == 1)
                        {
                            var itemIsMixedMains = itemIn.OrderBy(i => i.EXP_MEST_ID).OrderBy(n => n.IS_MIXED_MAIN ?? 999999).OrderByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(p => p.NUMBER_H_N).ThenBy(p => p.USING_COUNT_NUMBER).ToList();

                            foreach (var itemIsMixed in itemIsMixedMains)
                            {
                                this._ExpMestMetyReqADOCommonsMix.Add(itemIsMixed);

                                var childMixed = itemIn.Where(o => o.EXP_MEST_ID == itemIsMixed.EXP_MEST_ID && o.IS_MIXED_MAIN != 1 && o.MIXED_INFUSION == itemIsMixed.MIXED_INFUSION).OrderByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(p => p.NUMBER_H_N).ThenBy(p => p.USING_COUNT_NUMBER).ToList();

                                this._ExpMestMetyReqADOCommonsMix.AddRange(childMixed);
                            }

                        }
                        else if (rdo._WorkPlaceSDO.IsOrderByType == 0)
                        {
                            var itemIsMixedMains = itemIn.OrderBy(i => i.EXP_MEST_ID).OrderBy(n => n.IS_MIXED_MAIN ?? 999999).OrderBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(q => q.ID).ThenBy(p => p.NUMBER_H_N).ThenBy(n => n.USING_COUNT_NUMBER).ToList();

                            foreach (var itemIsMixed in itemIsMixedMains)
                            {
                                this._ExpMestMetyReqADOCommonsMix.Add(itemIsMixed);

                                var childMixed = itemIn.Where(o => o.EXP_MEST_ID == itemIsMixed.EXP_MEST_ID && o.IS_MIXED_MAIN != 1 && o.MIXED_INFUSION == itemIsMixed.MIXED_INFUSION).OrderBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(q => q.ID).ThenBy(p => p.NUMBER_H_N).ThenBy(n => n.USING_COUNT_NUMBER).ToList();

                                this._ExpMestMetyReqADOCommonsMix.AddRange(childMixed);
                            }
                        }
                        else if (rdo._WorkPlaceSDO.IsOrderByType == 3)
                        {
                            var itemIsMixedMains = itemIn.OrderBy(i => i.EXP_MEST_ID).OrderBy(n => n.IS_MIXED_MAIN ?? 999999).OrderBy(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(p => p.NUMBER_H_N).ThenBy(n => n.USING_COUNT_NUMBER).ToList();

                            foreach (var itemIsMixed in itemIsMixedMains)
                            {
                                this._ExpMestMetyReqADOCommonsMix.Add(itemIsMixed);

                                var childMixed = itemIn.Where(o => o.EXP_MEST_ID == itemIsMixed.EXP_MEST_ID && o.IS_MIXED_MAIN != 1 && o.MIXED_INFUSION == itemIsMixed.MIXED_INFUSION).OrderBy(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(p => p.NUMBER_H_N).ThenBy(n => n.USING_COUNT_NUMBER).ToList();

                                this._ExpMestMetyReqADOCommonsMix.AddRange(childMixed);
                            }
                        }
                        else if (rdo._WorkPlaceSDO.IsOrderByType == 4)
                        {
                            foreach (var itemIsMixed in itemIn)
                            {
                                this._ExpMestMetyReqADOCommonsMix.AddRange(ProcessSortListExpMestMetyReq(new List<ExpMestMetyReqADO>() { itemIsMixed }));

                                var childMixed = itemIn.Where(o => o.EXP_MEST_ID == itemIsMixed.EXP_MEST_ID && o.IS_MIXED_MAIN != 1 && o.MIXED_INFUSION == itemIsMixed.MIXED_INFUSION).ToList();

                                this._ExpMestMetyReqADOCommonsMix.AddRange(ProcessSortListExpMestMetyReq(childMixed));
                            }
                        }
                    }
                }
                else if (this._ExpMestMetyReqADOs != null
                    && this._ExpMestMetyReqADOs.Count > 0
                    && rdo._WorkPlaceSDO != null)
                {
                    this._ExpMestMetyReqADOCommons = new List<ExpMestMetyReqADO>();
                    this._ExpMestMetyReqADOCommonsMix = new List<ExpMestMetyReqADO>();
                    this._ExpMestMetyReqADOCommons_Merge = new List<ExpMestMetyReqADO>();
                    List<ExpMestMetyReqADO> orderADO = new List<ExpMestMetyReqADO>();
                    orderADO.AddRange(this._ExpMestMetyReqADOs);

                    var orderADO1 = orderADO.GroupBy(o => o.TDL_MEDICINE_TYPE_ID);

                    Inventec.Common.Logging.LogSystem.Info("_ExpMestMedicinesAll: " + Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => _ExpMestMedicinesAll), _ExpMestMedicinesAll));

                    Inventec.Common.Logging.LogSystem.Info(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => ServiceReq), ServiceReq));

                    foreach (var item in orderADO1)
                    {
                        //var item1 = item.OrderByDescending(o => o.PREVIOUS_USING_COUNT).ToList();
                        //PreviousUseDay = item1.FirstOrDefault().PREVIOUS_USING_COUNT != null ? item1.FirstOrDefault().PREVIOUS_USING_COUNT : 0;

                        foreach (var item2 in item)
                        {
                            count = 0;
                            PreviousUseDay = null;
                            List<HIS_EXP_MEST_MEDICINE> lstCheck = new List<HIS_EXP_MEST_MEDICINE>();

                            if (item2.PREVIOUS_USING_COUNT.HasValue && item2.PREVIOUS_USING_COUNT.Value > 0)
                            {
                                PreviousUseDay = item2.PREVIOUS_USING_COUNT;
                            }

                            if (ServiceReq != null)
                            {
                                var CountServideReq = ServiceReq.Where(o => o.INTRUCTION_TIME <= item2.INTRUCTION_TIME).Select(o => o.ID).ToList();
                                if (CountServideReq != null && CountServideReq.Count > 0)
                                {
                                    foreach (var itemDem in CountServideReq)
                                    {
                                        var check = _ExpMestMedicinesAll.Where(o => o.TDL_MEDICINE_TYPE_ID == item2.TDL_MEDICINE_TYPE_ID && o.TDL_TREATMENT_ID == rdo._Treatment.ID && o.TDL_SERVICE_REQ_ID == itemDem).ToList();

                                        count += check.Count();

                                        if (PreviousUseDay == null)
                                        {
                                            if (check != null && check.Count > 0)
                                            {
                                                lstCheck.AddRange(check);
                                            }
                                        }
                                    }
                                }
                            }

                            if (lstCheck != null && lstCheck.Count > 0)
                            {
                                var Check1 = lstCheck.Where(o => o.PREVIOUS_USING_COUNT != null).OrderByDescending(o => o.PREVIOUS_USING_COUNT).ToList();
                                if (Check1 != null && Check1.Count > 0)
                                {
                                    PreviousUseDay = Check1.FirstOrDefault().PREVIOUS_USING_COUNT;
                                }
                            }

                            PreviousUseDay = PreviousUseDay != null ? PreviousUseDay : 0;

                            item2.USING_COUNT_NUMBER = PreviousUseDay + count;
                        }

                        #region đếm số lần sử dụng thuốc "trong ngày"

                        var OrderNumByType = item.GroupBy(o => o.NUMBER_BY_TYPE).Select(p => p.ToList()).ToList();

                        foreach (var iGroup in OrderNumByType)
                        {
                            for (int i = 0; i < iGroup.Count; i++)
                            {
                                if (iGroup[i].NUMBER_BY_TYPE > 0)
                                {
                                    string NumberOfUseInDay = "";
                                    if (i == 0)
                                    {
                                        NumberOfUseInDay = iGroup[i].NUMBER_BY_TYPE.ToString();
                                    }
                                    else
                                    {
                                        NumberOfUseInDay = iGroup[i].NUMBER_BY_TYPE.ToString() + "." + i.ToString();
                                    }

                                    iGroup[i].NUMBER_OF_USE_IN_DAY = NumberOfUseInDay;

                                    this._ExpMestMetyReqADOs.FirstOrDefault(o => o.ID == iGroup[i].ID).NUMBER_OF_USE_IN_DAY = iGroup[i].NUMBER_OF_USE_IN_DAY;
                                }
                            }
                        }

                        #endregion
                    }

                    List<long> IDS = new List<long>();
                    var groupADO1 = orderADO.OrderBy(p => p.INTRUCTION_TIME).ThenBy(o => o.USE_TIME).ThenBy(n => n.ID).GroupBy(o => o.MEDICINE_USE_FORM_ID).ToList();

                    foreach (var itemADO2 in groupADO1)
                    {
                        var groupADO2 = itemADO2.OrderBy(p => p.INTRUCTION_TIME).ThenBy(o => o.USE_TIME).ThenBy(n => n.ID).GroupBy(o => o.ACTIVE_INGR_BHYT_CODE);

                        foreach (var itemADO3 in groupADO2)
                        {
                            long dem = 0;
                            foreach (var itemADO4 in itemADO3)
                            {
                                if (itemADO4.IS_NUMBERED_TRACKING == 1 && !IDS.Contains(itemADO4.ID))
                                {
                                    dem++;
                                    itemADO4.NUMBER_USE_AND_ACTIVE = dem;
                                }
                                IDS.Add(itemADO4.ID);
                            }
                        }
                    }

                    foreach (var item in this._ExpMestMetyReqADOs)
                    {
                        var lstcheck = orderADO.FirstOrDefault(o => o.ID == item.ID);

                        if (lstcheck != null)
                        {
                            item.USING_COUNT_NUMBER = lstcheck.USING_COUNT_NUMBER;

                            if (item.IS_NUMBERED_TRACKING == 1 && item.IS_NOT_TREATMENT_DAY_COUNT != 1)
                            {
                                item.NUMBER_USE_AND_ACTIVE = lstcheck.NUMBER_USE_AND_ACTIVE;
                            }
                            else
                            {
                                item.NUMBER_USE_AND_ACTIVE = null;
                            }
                        }
                    }
                    var dataMedicine = this._ExpMestMetyReqADOs.Where(p => (p.USE_TIME <= p.INTRUCTION_DATE || p.USE_TIME == null) && p.USED_FOR_TRACKING_ID == null).OrderBy(o => o.INTRUCTION_DATE).ToList();
                    this.DataMedicine_Merge(dataMedicine, this._ExpMestMetyReqADOCommons_Merge);

                    //this._ExpMestMetyReqADOs = this._ExpMestMetyReqADOs.OrderBy(o => o.INTRUCTION_DATE).ToList();
                    var _ExpMestMetyReqADOsNoMix = this._ExpMestMetyReqADOs.Where(p => p.MIXED_INFUSION == null && (p.USE_TIME <= p.INTRUCTION_DATE || p.USE_TIME == null) && p.USED_FOR_TRACKING_ID == null).OrderBy(o => o.INTRUCTION_DATE).ToList();
                    var _ExpMestMetyReqADOsMix = this._ExpMestMetyReqADOs.Where(p => p.MIXED_INFUSION != null && (p.USE_TIME <= p.INTRUCTION_DATE || p.USE_TIME == null) && p.USED_FOR_TRACKING_ID == null).OrderBy(o => o.INTRUCTION_DATE).ToList();
                    var dataGroupsIntructionNoMix = _ExpMestMetyReqADOsNoMix.GroupBy(o => o.INTRUCTION_DATE).Select(o => o.ToList()).ToList();
                    var dataGroupsIntructionMix = _ExpMestMetyReqADOsMix.GroupBy(o => o.INTRUCTION_DATE).Select(o => o.ToList()).ToList();

                    foreach (var itemIn in dataGroupsIntructionNoMix)
                    {
                        if (rdo._WorkPlaceSDO.IsOrderByType == 2)
                        {
                            List<ExpMestMetyReqADO> _dataNews1 = new List<ExpMestMetyReqADO>();
                            var itemOrder = itemIn.OrderByDescending(p => p.MEDICINE_GROUP_NUM_ORDER).ToList();
                            var dataGroups = itemOrder.GroupBy(p => p.MEDICINE_GROUP_NUM_ORDER).Select(p => p.ToList()).ToList();
                            foreach (var itemGr in dataGroups)
                            {
                                var dtGroups = itemGr.OrderByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();
                                _dataNews1.AddRange(dtGroups);
                            }

                            this._ExpMestMetyReqADOCommons.AddRange(_dataNews1);
                        }
                        else if (rdo._WorkPlaceSDO.IsOrderByType == 1)
                        {
                            this._ExpMestMetyReqADOCommons.AddRange(itemIn.OrderByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList());

                        }
                        else if (rdo._WorkPlaceSDO.IsOrderByType == 0)
                        {
                            this._ExpMestMetyReqADOCommons.AddRange(itemIn.OrderBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(q => q.ID).ThenBy(p => p.NUMBER_H_N).ThenBy(n => n.USING_COUNT_NUMBER).ToList());

                        }
                        else if (rdo._WorkPlaceSDO.IsOrderByType == 3)
                        {
                            this._ExpMestMetyReqADOCommons.AddRange(itemIn.OrderBy(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList());
                        }
                        else if (rdo._WorkPlaceSDO.IsOrderByType == 4)
                        {
                            this._ExpMestMetyReqADOCommons.AddRange(ProcessSortListExpMestMetyReq(itemIn));
                        }
                    }

                    //thuốc pha truyền
                    foreach (var itemIn in dataGroupsIntructionMix)
                    {
                        if (rdo._WorkPlaceSDO.IsOrderByType == 2)
                        {
                            var itemIsMixedMains = itemIn.OrderBy(i => i.EXP_MEST_ID).OrderBy(n => n.IS_MIXED_MAIN ?? 999999).OrderByDescending(p => p.MEDICINE_GROUP_NUM_ORDER).ThenByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();

                            foreach (var itemIsMixed in itemIsMixedMains)
                            {
                                this._ExpMestMetyReqADOCommonsMix.Add(itemIsMixed);

                                var childMixed = itemIn.Where(o => o.EXP_MEST_ID == itemIsMixed.EXP_MEST_ID && o.IS_MIXED_MAIN != 1 && o.MIXED_INFUSION == itemIsMixed.MIXED_INFUSION).OrderByDescending(p => p.MEDICINE_GROUP_NUM_ORDER).ThenByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();

                                this._ExpMestMetyReqADOCommonsMix.AddRange(childMixed);
                            }
                        }
                        else if (rdo._WorkPlaceSDO.IsOrderByType == 1)
                        {
                            var itemIsMixedMains = itemIn.OrderBy(i => i.EXP_MEST_ID).OrderBy(n => n.IS_MIXED_MAIN ?? 999999).OrderByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();

                            foreach (var itemIsMixed in itemIsMixedMains)
                            {
                                this._ExpMestMetyReqADOCommonsMix.Add(itemIsMixed);

                                var childMixed = itemIn.Where(o => o.EXP_MEST_ID == itemIsMixed.EXP_MEST_ID && o.IS_MIXED_MAIN != 1 && o.MIXED_INFUSION == itemIsMixed.MIXED_INFUSION).OrderByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();

                                this._ExpMestMetyReqADOCommonsMix.AddRange(childMixed);
                            }
                        }
                        else if (rdo._WorkPlaceSDO.IsOrderByType == 0)
                        {

                            var itemIsMixedMains = itemIn.OrderBy(i => i.EXP_MEST_ID).OrderBy(n => n.IS_MIXED_MAIN ?? 999999).OrderBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(q => q.ID).ThenBy(p => p.NUMBER_H_N).ThenBy(n => n.USING_COUNT_NUMBER).ToList();

                            foreach (var itemIsMixed in itemIsMixedMains)
                            {
                                this._ExpMestMetyReqADOCommonsMix.Add(itemIsMixed);

                                var childMixed = itemIn.Where(o => o.EXP_MEST_ID == itemIsMixed.EXP_MEST_ID && o.IS_MIXED_MAIN != 1 && o.MIXED_INFUSION == itemIsMixed.MIXED_INFUSION).OrderBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(q => q.ID).ThenBy(p => p.NUMBER_H_N).ThenBy(n => n.USING_COUNT_NUMBER).ToList();

                                this._ExpMestMetyReqADOCommonsMix.AddRange(childMixed);
                            }
                        }
                        else if (rdo._WorkPlaceSDO.IsOrderByType == 3)
                        {
                            var itemIsMixedMains = itemIn.OrderBy(i => i.EXP_MEST_ID).OrderBy(n => n.IS_MIXED_MAIN ?? 999999).OrderBy(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();

                            foreach (var itemIsMixed in itemIsMixedMains)
                            {
                                this._ExpMestMetyReqADOCommonsMix.Add(itemIsMixed);

                                var childMixed = itemIn.Where(o => o.EXP_MEST_ID == itemIsMixed.EXP_MEST_ID && o.IS_MIXED_MAIN != 1 && o.MIXED_INFUSION == itemIsMixed.MIXED_INFUSION).OrderBy(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();

                                this._ExpMestMetyReqADOCommonsMix.AddRange(childMixed);
                            }
                        }
                        else if (rdo._WorkPlaceSDO.IsOrderByType == 4)
                        {
                            foreach (var itemIsMixed in itemIn)
                            {
                                this._ExpMestMetyReqADOCommonsMix.AddRange(ProcessSortListExpMestMetyReq(new List<ExpMestMetyReqADO>() { itemIsMixed }));

                                var childMixed = itemIn.Where(o => o.EXP_MEST_ID == itemIsMixed.EXP_MEST_ID && o.IS_MIXED_MAIN != 1 && o.MIXED_INFUSION == itemIsMixed.MIXED_INFUSION).ToList();

                                this._ExpMestMetyReqADOCommonsMix.AddRange(ProcessSortListExpMestMetyReq(childMixed));
                            }
                        }
                    }

                }
                else if (this._ExpMestMetyReqADOs != null && this._ExpMestMetyReqADOs.Count > 0)
                {

                    this._ExpMestMetyReqADOCommons = new List<ExpMestMetyReqADO>();
                    this._ExpMestMetyReqADOCommonsMix = new List<ExpMestMetyReqADO>();
                    this._ExpMestMetyReqADOCommons_Merge = new List<ExpMestMetyReqADO>();
                    List<ExpMestMetyReqADO> orderADO = new List<ExpMestMetyReqADO>();
                    orderADO.AddRange(this._ExpMestMetyReqADOs);

                    var orderADO1 = orderADO.GroupBy(o => o.TDL_MEDICINE_TYPE_ID);
                    foreach (var item in orderADO1)
                    {
                        var item1 = item.OrderByDescending(o => o.PREVIOUS_USING_COUNT).ToList();
                        PreviousUseDay = item1.FirstOrDefault().PREVIOUS_USING_COUNT != null ? item1.FirstOrDefault().PREVIOUS_USING_COUNT : 0;

                        foreach (var item2 in item)
                        {
                            PreviousUseDay = null;
                            List<HIS_EXP_MEST_MEDICINE> lstCheck = new List<HIS_EXP_MEST_MEDICINE>();

                            if (item2.PREVIOUS_USING_COUNT != null)
                            {
                                PreviousUseDay = item2.PREVIOUS_USING_COUNT;
                            }

                            if (ServiceReq != null)
                            {
                                var CountServideReq = ServiceReq.Where(o => o.INTRUCTION_TIME <= item2.INTRUCTION_TIME).Select(o => o.ID).ToList();
                                if (CountServideReq != null && CountServideReq.Count > 0)
                                {
                                    foreach (var itemDem in CountServideReq)
                                    {
                                        var check = _ExpMestMedicinesAll.Where(o => o.TDL_MEDICINE_TYPE_ID == item2.TDL_MEDICINE_TYPE_ID && o.TDL_TREATMENT_ID == rdo._Treatment.ID && o.TDL_SERVICE_REQ_ID == itemDem).ToList();

                                        count += check.Count();

                                        if (PreviousUseDay == null)
                                        {
                                            if (check != null && check.Count > 0)
                                            {
                                                lstCheck.AddRange(check);
                                            }
                                        }
                                    }
                                }
                            }

                            if (PreviousUseDay == null && lstCheck != null && lstCheck.Count > 0)
                            {
                                var Check1 = lstCheck.Where(o => o.PREVIOUS_USING_COUNT != null).OrderByDescending(o => o.PREVIOUS_USING_COUNT).ToList();
                                if (Check1 != null && Check1.Count > 0)
                                {
                                    PreviousUseDay = Check1.FirstOrDefault().PREVIOUS_USING_COUNT != null ? Check1.FirstOrDefault().PREVIOUS_USING_COUNT : 0;
                                }
                            }

                            PreviousUseDay = PreviousUseDay != null ? PreviousUseDay : 0;

                            item2.USING_COUNT_NUMBER = PreviousUseDay + count;
                        }

                        #region đếm số lần sử dụng thuốc "trong ngày"

                        var OrderNumByType = item.GroupBy(o => o.NUMBER_BY_TYPE).Select(p => p.ToList()).ToList();

                        foreach (var iGroup in OrderNumByType)
                        {
                            for (int i = 0; i < iGroup.Count; i++)
                            {
                                if (iGroup[i].NUMBER_BY_TYPE > 0)
                                {
                                    string NumberOfUseInDay = "";
                                    if (i == 0)
                                    {
                                        NumberOfUseInDay = iGroup[i].NUMBER_BY_TYPE.ToString();
                                    }
                                    else
                                    {
                                        NumberOfUseInDay = iGroup[i].NUMBER_BY_TYPE.ToString() + "." + i.ToString();
                                    }

                                    iGroup[i].NUMBER_OF_USE_IN_DAY = NumberOfUseInDay;

                                    this._ExpMestMetyReqADOs.FirstOrDefault(o => o.ID == iGroup[i].ID).NUMBER_OF_USE_IN_DAY = iGroup[i].NUMBER_OF_USE_IN_DAY;
                                }
                            }
                        }

                        #endregion
                    }

                    List<long> IDS = new List<long>();

                    var groupADO1 = orderADO.OrderBy(p => p.INTRUCTION_TIME).ThenBy(o => o.USE_TIME).ThenBy(n => n.ID).GroupBy(o => o.MEDICINE_USE_FORM_ID).ToList();

                    foreach (var itemADO2 in groupADO1)
                    {
                        var groupADO2 = itemADO2.OrderBy(p => p.INTRUCTION_TIME).ThenBy(o => o.USE_TIME).ThenBy(n => n.ID).GroupBy(o => o.ACTIVE_INGR_BHYT_CODE);

                        foreach (var itemADO3 in groupADO2)
                        {
                            long dem = 0;
                            foreach (var itemADO4 in itemADO3)
                            {
                                if (itemADO4.IS_NUMBERED_TRACKING == 1 && !IDS.Contains(itemADO4.ID))
                                {
                                    dem++;
                                    itemADO4.NUMBER_USE_AND_ACTIVE = dem;
                                }
                                IDS.Add(itemADO4.ID);
                            }
                        }
                    }

                    foreach (var item in this._ExpMestMetyReqADOs)
                    {
                        var lstcheck = orderADO.FirstOrDefault(o => o.ID == item.ID);

                        if (lstcheck != null)
                        {
                            item.USING_COUNT_NUMBER = lstcheck.USING_COUNT_NUMBER;

                            if (item.IS_NUMBERED_TRACKING == 1 && item.IS_NOT_TREATMENT_DAY_COUNT != 1)
                            {
                                item.NUMBER_USE_AND_ACTIVE = lstcheck.NUMBER_USE_AND_ACTIVE;
                            }
                            else
                            {
                                item.NUMBER_USE_AND_ACTIVE = null;
                            }
                        }
                    }

                    var dataMedicine = this._ExpMestMetyReqADOs.Where(p => (p.USE_TIME <= p.INTRUCTION_DATE || p.USE_TIME == null) && p.USED_FOR_TRACKING_ID == null).OrderBy(o => o.INTRUCTION_DATE).ToList();
                    this.DataMedicine_Merge(dataMedicine, this._ExpMestMetyReqADOCommons_Merge);

                    var _ExpMestMetyReqADOsNoMix = this._ExpMestMetyReqADOs.Where(p => p.MIXED_INFUSION == null && (p.USE_TIME <= p.INTRUCTION_DATE || p.USE_TIME == null) && p.USED_FOR_TRACKING_ID == null).OrderBy(o => o.INTRUCTION_DATE).ToList();
                    var _ExpMestMetyReqADOsMix = this._ExpMestMetyReqADOs.Where(p => p.MIXED_INFUSION != null && (p.USE_TIME <= p.INTRUCTION_DATE || p.USE_TIME == null) && p.USED_FOR_TRACKING_ID == null).OrderBy(o => o.INTRUCTION_DATE).ToList();

                    var dataGroupsIntructionNoMix = _ExpMestMetyReqADOsNoMix.GroupBy(o => o.INTRUCTION_DATE).Select(o => o.ToList()).ToList();
                    var dataGroupsIntructionMix = _ExpMestMetyReqADOsMix.GroupBy(o => o.INTRUCTION_DATE).Select(o => o.ToList()).ToList();

                    foreach (var itemIn in dataGroupsIntructionNoMix)
                    {
                        this._ExpMestMetyReqADOCommons.AddRange(itemIn.OrderBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(p => p.USING_COUNT_NUMBER).ToList());
                    }

                    //thuốc pha truyền
                    foreach (var itemIn in dataGroupsIntructionMix)
                    {
                        var itemIsMixedMains = itemIn.OrderBy(i => i.EXP_MEST_ID).OrderBy(n => n.IS_MIXED_MAIN ?? 999999).OrderBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(p => p.USING_COUNT_NUMBER).ToList();

                        foreach (var itemIsMixed in itemIsMixedMains)
                        {
                            this._ExpMestMetyReqADOCommonsMix.Add(itemIsMixed);

                            var childMixed = itemIn.Where(o => o.EXP_MEST_ID == itemIsMixed.EXP_MEST_ID && o.IS_MIXED_MAIN != 1 && o.MIXED_INFUSION == itemIsMixed.MIXED_INFUSION).OrderBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(p => p.USING_COUNT_NUMBER).ToList();

                            this._ExpMestMetyReqADOCommonsMix.AddRange(childMixed);
                        }
                    }

                }

                if (_ExpMestMetyReqADOCommonsMix != null && _ExpMestMetyReqADOCommonsMix.Count > 0)
                {
                    _ExpMestMetyReqADOCommonsMix = _ExpMestMetyReqADOCommonsMix.Distinct().ToList();
                }

                this._ExpMestMetyReqADOCommonsDuTru = new List<ExpMestMetyReqADO>();
                this._ExpMestMetyReqADOCommonsTHDT = new List<ExpMestMetyReqADO>();
                this._MediInfusionDutru = new List<ExpMestMetyReqADO>();
                this._MediInfusionTHDT = new List<ExpMestMetyReqADO>();
                this._ServiceClsDuTru = new List<ServiceCLS>();
                this._ServiceClsTHDT = new List<ServiceCLS>();
                this._ServiceTtDuTru = new List<ServiceCLS>();
                this._ServiceTtTHDT = new List<ServiceCLS>();
                this.MedicineDuTruAndThucHien();

                long IntructionTimeT = 0;

                int Number_VT_YHCT = (this._ExpMestMetyReqADOCommons != null && this._ExpMestMetyReqADOCommons.Count > 0) ? this._ExpMestMetyReqADOCommons.Where(o => o.MEDICINE_LINE_ID == IMSys.DbConfig.HIS_RS.HIS_MEDICINE_LINE.ID__VT_YHCT).Count() : 0;

                int dem_VT_YHCT = 1;
                foreach (var item in this._ExpMestMetyReqADOCommons)
                {
                    if (item.INTRUCTION_DATE != IntructionTimeT)
                    {
                        item.INTRUCTION_TIME_STR = item.INTRUCTION_DATE;
                        IntructionTimeT = item.INTRUCTION_DATE;
                    }
                    else
                    {
                        item.INTRUCTION_TIME_STR = 0;
                    }

                    if (item.MEDICINE_LINE_ID == IMSys.DbConfig.HIS_RS.HIS_MEDICINE_LINE.ID__VT_YHCT)
                    {
                        string HDSD = item.TUTORIAL_WITH_ENTER;
                        if (dem_VT_YHCT != Number_VT_YHCT)
                        {
                            item.TUTORIAL_WITH_ENTER = null;
                        }
                        else
                        {
                            item.TUTORIAL_WITH_ENTER = "\n" + HDSD;
                        }
                        dem_VT_YHCT++;
                    }
                    else
                    {
                        string HDSD = item.TUTORIAL_WITH_ENTER;
                        item.TUTORIAL_WITH_ENTER = "\n" + HDSD;
                    }
                }

                //Vật tư dự trù
                this._ExpMestMatyReqADOsDuTru = new List<ExpMestMatyReqADO>();

                if (_ServiceReqDuTrus != null && _ServiceReqDuTrus.Count > 0)
                {
                    this._ExpMestMatyReqADOsDuTru = _ExpMestMatyReqADOs.Where(o => _ServiceReqDuTrus.Select(p => p.ID).Contains(o.TDL_SERVICE_REQ_ID ?? 0)).ToList() ?? null;
                }

                //Vật tư thực hiện dự trù
                this._ExpMestMatyReqADOsTHDT = new List<ExpMestMatyReqADO>();

                if (_ServiceReqTHDT != null && _ServiceReqTHDT.Count > 0)
                {
                    this._ExpMestMatyReqADOsTHDT = _ExpMestMatyReqADOs.Where(o => _ServiceReqTHDT.Select(p => p.ID).Contains(o.TDL_SERVICE_REQ_ID ?? 0)).ToList() ?? null;
                }

                var servicereqIdDTs = _ExpMestMetyReqADOCommonsDuTru.Select(o => o.TDL_SERVICE_REQ_ID).Distinct().ToList() ?? null;
                var servicereqIdTHDTs = _ExpMestMetyReqADOCommonsTHDT.Select(o => o.TDL_SERVICE_REQ_ID).Distinct().ToList() ?? null;

                var serviceIdClsDTs = _ServiceClsDuTru.Select(o => o.SERVICE_REQ_ID).Distinct().ToList() ?? null;
                var serviceIdClsTHDTs = _ServiceClsTHDT.Select(o => o.SERVICE_REQ_ID).Distinct().ToList() ?? null;

                var serviceIdTtDTs = _ServiceTtDuTru.Select(o => o.SERVICE_REQ_ID).Distinct().ToList() ?? null;
                var serviceIdTtTHDTs = _ServiceTtTHDT.Select(o => o.SERVICE_REQ_ID).Distinct().ToList() ?? null;

                var VTservicereqIdDTs = _ExpMestMatyReqADOsDuTru.Select(o => o.TDL_SERVICE_REQ_ID).Distinct().ToList() ?? null;
                var VTservicereqIdTHDTs = _ExpMestMatyReqADOsTHDT.Select(o => o.TDL_SERVICE_REQ_ID).Distinct().ToList() ?? null;

                var _ServiceReqDuTrus_T = _ServiceReqDuTrus.Where(o => servicereqIdDTs.Contains(o.ID)).OrderBy(o => o.USE_TIME).ToList() ?? null;
                var _ServiceReqTHDT_T = _ServiceReqTHDT.Where(o => servicereqIdTHDTs.Contains(o.ID)).OrderBy(o => o.USE_TIME).ToList() ?? null;

                _ServiceReqDuTrus_T.ForEach(o => o.IS_NOT_SHOW_MATERIAL_TRACKING = 1);
                _ServiceReqTHDT_T.ForEach(o => o.IS_NOT_SHOW_MATERIAL_TRACKING = 1);

                #region y lệnh thuốc pha truyền dự trù
                var servicereqIdDTs_Mix = _MediInfusionDutru.Select(o => o.TDL_SERVICE_REQ_ID).Distinct().ToList() ?? null;
                var servicereqIdTHDTs_Mix = _MediInfusionTHDT.Select(o => o.TDL_SERVICE_REQ_ID).Distinct().ToList() ?? null;


                var _ServiceReqDuTrus_T_Mix = _ServiceReqDuTrus.Where(o => servicereqIdDTs_Mix.Contains(o.ID)).OrderBy(o => o.USE_TIME).ToList() ?? null;
                var _ServiceReqTHDT_T_Mix = _ServiceReqTHDT.Where(o => servicereqIdTHDTs_Mix.Contains(o.ID)).OrderBy(o => o.USE_TIME).ToList() ?? null;

                _ServiceReqDuTrus_T_Mix.ForEach(o => o.IS_NOT_SHOW_MATERIAL_TRACKING = 1);
                _ServiceReqTHDT_T_Mix.ForEach(o => o.IS_NOT_SHOW_MATERIAL_TRACKING = 1);
                #endregion

                var _ServiceReqDuTrus_VT = _ServiceReqDuTrus.Where(o => VTservicereqIdDTs.Contains(o.ID)).OrderBy(o => o.USE_TIME).ToList() ?? null;
                var _ServiceReqTHDT_VT = _ServiceReqTHDT.Where(o => VTservicereqIdTHDTs.Contains(o.ID)).OrderBy(o => o.USE_TIME).ToList() ?? null;

                var _ServiceReqDuTrus_Cls = _ServiceReqDuTrus.Where(o => serviceIdClsDTs.Contains(o.ID)).OrderBy(o => o.USE_TIME).ToList() ?? null;
                var _ServiceReqTHDT_Cls = _ServiceReqTHDT.Where(o => serviceIdClsTHDTs.Contains(o.ID)).OrderBy(o => o.USE_TIME).ToList() ?? null;
                var _ServiceReqDuTrus_Tt = _ServiceReqDuTrus.Where(o => serviceIdTtDTs.Contains(o.ID)).OrderBy(o => o.USE_TIME).ToList() ?? null;
                var _ServiceReqTHDT_Tt = _ServiceReqTHDT.Where(o => serviceIdTtTHDTs.Contains(o.ID)).OrderBy(o => o.USE_TIME).ToList() ?? null;

                _ServiceReqDuTrus_VT.ForEach(o => o.IS_NOT_SHOW_MEDICINE_TRACKING = 1);
                _ServiceReqTHDT_VT.ForEach(o => o.IS_NOT_SHOW_MEDICINE_TRACKING = 1);

                _ServiceReqDuTrus_Cls.ForEach(o => { o.IS_NOT_SHOW_MEDICINE_TRACKING = null; o.IS_NOT_SHOW_MATERIAL_TRACKING = null; });
                _ServiceReqTHDT_Cls.ForEach(o => { o.IS_NOT_SHOW_MEDICINE_TRACKING = null; o.IS_NOT_SHOW_MATERIAL_TRACKING = null; });
                _ServiceReqDuTrus_Tt.ForEach(o => { o.IS_NOT_SHOW_MEDICINE_TRACKING = null; o.IS_NOT_SHOW_MATERIAL_TRACKING = null; });
                _ServiceReqTHDT_Tt.ForEach(o => { o.IS_NOT_SHOW_MEDICINE_TRACKING = null; o.IS_NOT_SHOW_MATERIAL_TRACKING = null; });

                _ServiceReqDuTrus = new List<HIS_SERVICE_REQ>();

                _ServiceReqDuTrus.AddRange(_ServiceReqDuTrus_T);
                _ServiceReqDuTrus.AddRange(_ServiceReqDuTrus_VT);
                _ServiceReqDuTrus.AddRange(_ServiceReqDuTrus_T_Mix);
                _ServiceReqDuTrus.AddRange(_ServiceReqDuTrus_Cls);
                _ServiceReqDuTrus.AddRange(_ServiceReqDuTrus_Tt);

                _ServiceReqTHDT = new List<HIS_SERVICE_REQ>();
                _ServiceReqTHDT.AddRange(_ServiceReqTHDT_T);
                _ServiceReqTHDT.AddRange(_ServiceReqTHDT_VT);
                _ServiceReqTHDT.AddRange(_ServiceReqTHDT_T_Mix);
                _ServiceReqTHDT.AddRange(_ServiceReqTHDT_Cls);
                _ServiceReqTHDT.AddRange(_ServiceReqTHDT_Tt);

                _ServiceReqDuTrus = _ServiceReqDuTrus.Distinct().ToList();
                _ServiceReqTHDT = _ServiceReqTHDT.Distinct().ToList();

                Inventec.Common.Logging.LogSystem.Info(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => _ServiceReqDuTrus), _ServiceReqDuTrus));
                Inventec.Common.Logging.LogSystem.Info(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => _ServiceReqTHDT), _ServiceReqTHDT));

                this._ExpMestMatyReqADOs = this._ExpMestMatyReqADOs.Where(o => (o.USE_TIME <= o.INTRUCTION_TIME || o.USE_TIME == null) && o.USED_FOR_TRACKING_ID == null).OrderBy(o => o.INTRUCTION_TIME).ToList();

                long IntructionTimeVT = 0;
                foreach (var item in this._ExpMestMatyReqADOs)
                {
                    if (item.INTRUCTION_TIME != IntructionTimeVT)
                    {
                        item.INTRUCTION_TIME_STR = item.INTRUCTION_TIME;
                        IntructionTimeVT = item.INTRUCTION_TIME;
                    }
                    else
                    {
                        item.INTRUCTION_TIME_STR = 0;
                    }
                }

                List<RemedyCountADO> RemedyCountADONew = new List<RemedyCountADO>();

                if (this._RemedyCountADOs != null && this._RemedyCountADOs.Count > 0)
                {
                    RemedyCountADONew.AddRange(this._RemedyCountADOs.Where(o => o.EXP_MEST_ID == 0));
                }

                var listExpMestID = this._ExpMestMetyReqADOCommons.Select(o => o.EXP_MEST_ID).Distinct().ToList();

                foreach (var itemId in listExpMestID)
                {
                    if (this._RemedyCountADOs != null && this._RemedyCountADOs.Count > 0)
                    {
                        RemedyCountADONew.AddRange(this._RemedyCountADOs.Where(o => o.EXP_MEST_ID == itemId));
                    }
                }

                this._RemedyCountADOs = RemedyCountADONew;

                this._ServiceReqMetyADOs = this._ServiceReqMetyADOs.OrderBy(o => o.INTRUCTION_TIME_STR).ToList();
                long MetyADOTime = 0;
                _ServiceReqMetyADOs = ProcessSortListServiceReqMety(_ServiceReqMetyADOs);
                foreach (var item in _ServiceReqMetyADOs)
                {
                    if (MetyADOTime == item.INTRUCTION_TIME_STR)
                    {
                        item.INTRUCTION_TIME_STR = 0;
                    }
                    else
                    {
                        MetyADOTime = item.INTRUCTION_TIME_STR;
                    }
                }

                this._ServiceReqMatyADOs = this._ServiceReqMatyADOs.OrderBy(o => o.INTRUCTION_TIME_STR).ToList();

                long MatyADOTime = 0;
                foreach (var item in _ServiceReqMatyADOs)
                {
                    if (MatyADOTime == item.INTRUCTION_TIME_STR)
                    {
                        item.INTRUCTION_TIME_STR = 0;
                    }
                    else
                    {
                        MatyADOTime = item.INTRUCTION_TIME_STR;
                    }
                }

                //xếp ngày dịch vụ
                if (this._ServiceCLSs != null && this._ServiceCLSs.Count > 0 && (this._ServiceCLSs.Select(o => o.TDL_INTRUCTION_DATE).Distinct().Count() > 1))
                {

                    this._ServiceCLSs = this._ServiceCLSs.OrderBy(o => o.TDL_INTRUCTION_DATE).ToList();
                    long IntructionTimeDV = 0;
                    foreach (var item in this._ServiceCLSs)
                    {
                        if (item.TDL_INTRUCTION_DATE != IntructionTimeDV)
                        {
                            item.INTRUCTION_DATE_STR = item.TDL_INTRUCTION_DATE;
                            IntructionTimeDV = item.TDL_INTRUCTION_DATE;
                        }
                        else
                        {
                            item.INTRUCTION_DATE_STR = 0;
                        }
                    }
                }
                //xếp ngày dịch vụ
                if (this._ServiceCLSSplits != null && this._ServiceCLSSplits.Count > 0 && (this._ServiceCLSSplits.Select(o => o.TDL_INTRUCTION_DATE).Distinct().Count() > 1))
                {

                    this._ServiceCLSSplits = this._ServiceCLSSplits.OrderBy(o => o.TDL_INTRUCTION_DATE).ToList();
                    long IntructionTimeDV = 0;
                    foreach (var item in this._ServiceCLSSplits)
                    {
                        if (item.TDL_INTRUCTION_DATE != IntructionTimeDV)
                        {
                            item.INTRUCTION_DATE_STR = item.TDL_INTRUCTION_DATE;
                            IntructionTimeDV = item.TDL_INTRUCTION_DATE;
                        }
                        else
                        {
                            item.INTRUCTION_DATE_STR = 0;
                        }
                    }
                }

                //xếp ngày dịch vụ
                if (this._ServiceCLSOrders != null && this._ServiceCLSOrders.Count > 0 && (this._ServiceCLSOrders.Select(o => o.TDL_INTRUCTION_DATE).Distinct().Count() > 0))
                {
                    this._ServiceCLSOrders = this._ServiceCLSOrders.OrderBy(o => o.TDL_INTRUCTION_DATE).ThenBy(o => o.TYPE_ID).ToList();
                    long IntructionTimeDV = 0;
                    long? TestTypeIdOld = null;
                    string ServiceTypeNameOld = "";
                    foreach (var item in this._ServiceCLSOrders)
                    {
                        if (item.TDL_INTRUCTION_DATE != IntructionTimeDV)
                        {
                            item.INTRUCTION_DATE_STR = item.TDL_INTRUCTION_DATE;
                            IntructionTimeDV = item.TDL_INTRUCTION_DATE;
                        }
                        else
                        {
                            item.INTRUCTION_DATE_STR = 0;
                        }

                        if (item.TEST_TYPE_ID != TestTypeIdOld)
                        {
                            TestTypeIdOld = item.TEST_TYPE_ID;
                        }
                        else
                        {
                            item.TEST_TYPE_ID = null;
                            item.TEST_TYPE_CODE = null;
                            item.TEST_TYPE_NAME = null;
                        }

                        if (item.SERVICE_TYPE_NAME != ServiceTypeNameOld)
                        {
                            ServiceTypeNameOld = item.SERVICE_TYPE_NAME;
                        }
                        else
                        {
                            item.SERVICE_TYPE_NAME = null;
                        }
                    }
                }

                if (this._ServiceCLSSplitXNs != null && this._ServiceCLSSplitXNs.Count > 0 && (this._ServiceCLSSplitXNs.Select(o => o.TDL_INTRUCTION_DATE).Distinct().Count() > 0))
                {
                    long ServiceTypeId = 0;
                    List<ServiceCLS> _ServiceCLSSplitXNs_1 = new List<ServiceCLS>();
                    _ServiceCLSSplitXNs_1.AddRange(this._ServiceCLSSplitXNs);
                    _ServiceCLSSplitXNs_1 = _ServiceCLSSplitXNs_1.OrderBy(o => o.TDL_INTRUCTION_DATE).ThenBy(o => o.TYPE_ID).ThenBy(o => o.TEST_TYPE_ID).ToList();
                    var _SplitXN_Group = _ServiceCLSSplitXNs_1.GroupBy(o => new { o.TYPE_ID, o.TEST_TYPE_ID });
                    this._ServiceCLSSplitXNs = new List<ServiceCLS>();
                    foreach (var Group in _SplitXN_Group)
                    {
                        ServiceCLS cls = Group.FirstOrDefault();
                        cls.SERVICE_NAME = String.Join("; ", Group.Select(o => o.SERVICE_NAME).ToList());
                        if (ServiceTypeId == cls.TDL_SERVICE_TYPE_ID)
                        {
                            cls.SERVICE_TYPE_NAME = "";
                        }
                        else
                            ServiceTypeId = cls.TDL_SERVICE_TYPE_ID;
                        this._ServiceCLSSplitXNs.Add(cls);
                    }

                    this._ServiceCLSSplitXNs = this._ServiceCLSSplitXNs.OrderBy(o => o.TYPE_ID).ToList();
                }

                //xếp ngày dịch vụ máu
                if (this._Bloods != null && this._Bloods.Count > 0 && (this._Bloods.Select(o => o.TDL_INTRUCTION_DATE).Distinct().Count() > 1))
                {

                    this._Bloods = this._Bloods.OrderBy(o => o.TDL_INTRUCTION_DATE).ToList();
                    long IntructionTimeBlood = 0;
                    foreach (var item in this._Bloods)
                    {
                        if (item.TDL_INTRUCTION_DATE != IntructionTimeBlood)
                        {
                            item.INTRUCTION_DATE_STR = item.TDL_INTRUCTION_DATE;
                            IntructionTimeBlood = item.TDL_INTRUCTION_DATE;
                        }
                        else
                        {
                            item.INTRUCTION_DATE_STR = 0;
                        }
                    }
                }

                //xếp ngày dịch vụ khám
                if (this._ExamServices != null && this._ExamServices.Count > 0 && (this._ExamServices.Select(o => o.TDL_INTRUCTION_DATE).Distinct().Count() > 1))
                {

                    this._ExamServices = this._ExamServices.OrderBy(o => o.TDL_INTRUCTION_DATE).ToList();
                    long IntructionTimeExam = 0;
                    foreach (var item in this._ExamServices)
                    {
                        if (item.TDL_INTRUCTION_DATE != IntructionTimeExam)
                        {
                            item.INTRUCTION_DATE_STR = item.TDL_INTRUCTION_DATE;
                            IntructionTimeExam = item.TDL_INTRUCTION_DATE;
                        }
                        else
                        {
                            item.INTRUCTION_DATE_STR = 0;
                        }
                    }
                }

                long IntructionDateS = 0;

                lstServiceReqs = lstServiceReqs.OrderBy(o => o.INTRUCTION_DATE).ToList();
                var ServiceReqGroup = lstServiceReqs.GroupBy(o => o.TRACKING_ID).Select(p => p.ToList()).ToList();
                foreach (var itemG in ServiceReqGroup)
                {
                    foreach (var item in itemG)
                    {
                        if (item.INTRUCTION_DATE != IntructionDateS)
                        {
                            IntructionDateS = item.INTRUCTION_DATE;
                        }
                        else
                        {
                            item.INTRUCTION_DATE = 0;
                        }
                    }
                }

                Inventec.Common.Logging.LogSystem.Info("_ExpMestMetyReqADOs: " + Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => this._ExpMestMetyReqADOs), this._ExpMestMetyReqADOs));


                result = (this.templateType == ProcessorBase.PrintConfig.TemplateType.Excel) ? ProcessDataExcel() : ((this.templateType == ProcessorBase.PrintConfig.TemplateType.Word) ? ProcessDataWord() : ProcessDataXtraReport());

                Inventec.Common.Logging.LogSystem.Debug("Mps000062 ------ ProcessData----2");
            }
            catch (Exception ex)
            {
                result = false;
                Inventec.Common.Logging.LogSystem.Error(ex);
            }

            return result;
        }

        /// <summary>
        /// Lấy thuốc dự trù
        /// </summary>
        /// <returns></returns>
        public void MedicineDuTruAndThucHien()
        {
            try
            {
                if (this._ExpMestMetyReqADOs != null && this._ExpMestMetyReqADOs.Count > 0
                   )
                {
                    List<ExpMestMetyReqADO> _ExpMestMetyReqADOsDuTru = new List<ExpMestMetyReqADO>();
                    List<ExpMestMetyReqADO> _ExpMestMetyReqADOsTHDT = new List<ExpMestMetyReqADO>();


                    if (_ServiceReqDuTrus != null && _ServiceReqDuTrus.Count > 0)
                    {
                        _ExpMestMetyReqADOsDuTru = this._ExpMestMetyReqADOs.Where(o => _ServiceReqDuTrus.Select(p => p.ID).Contains(o.TDL_SERVICE_REQ_ID ?? 0)).OrderBy(o => o.INTRUCTION_DATE).ToList();
                    }

                    if (_ServiceReqTHDT != null && _ServiceReqTHDT.Count > 0)
                    {
                        _ExpMestMetyReqADOsTHDT = this._ExpMestMetyReqADOs.Where(o => _ServiceReqTHDT.Select(p => p.ID).Contains(o.TDL_SERVICE_REQ_ID ?? 0)).OrderBy(o => o.INTRUCTION_DATE).ToList();
                    }

                    this.DataMedicine_Merge(_ExpMestMetyReqADOsDuTru, this._ExpMestMetyReqADOCommonsDuTru_Merge);


                    var dataGroupsIntructionDuTru = (_ExpMestMetyReqADOsDuTru != null && _ExpMestMetyReqADOsDuTru.Count > 0) ? _ExpMestMetyReqADOsDuTru.Where(p => p.MIXED_INFUSION == null).GroupBy(o => o.INTRUCTION_DATE).Select(o => o.ToList()).ToList() : null;
                    var dataGroupsIntructionDuTruMix = (_ExpMestMetyReqADOsDuTru != null && _ExpMestMetyReqADOsDuTru.Count > 0) ? _ExpMestMetyReqADOsDuTru.Where(p => p.MIXED_INFUSION != null).GroupBy(o => o.INTRUCTION_DATE).Select(o => o.ToList()).ToList() : null;

                    var dataGroupsIntructionTHDT = (_ExpMestMetyReqADOsTHDT != null && _ExpMestMetyReqADOsTHDT.Count > 0) ? _ExpMestMetyReqADOsTHDT.Where(p => p.MIXED_INFUSION == null).GroupBy(o => o.INTRUCTION_DATE).Select(o => o.ToList()).ToList() : null;
                    var dataGroupsIntructionTHDTMix = (_ExpMestMetyReqADOsTHDT != null && _ExpMestMetyReqADOsTHDT.Count > 0) ? _ExpMestMetyReqADOsTHDT.Where(p => p.MIXED_INFUSION != null).GroupBy(o => o.INTRUCTION_DATE).Select(o => o.ToList()).ToList() : null;

                    #region thuốc dự trù
                    if (dataGroupsIntructionDuTru != null && dataGroupsIntructionDuTru.Count() > 0)
                    {
                        foreach (var itemIn in dataGroupsIntructionDuTru)
                        {
                            if (rdo._WorkPlaceSDO.IsOrderByType == 2)
                            {
                                List<ExpMestMetyReqADO> _dataNews1 = new List<ExpMestMetyReqADO>();
                                var itemOrder = itemIn.OrderByDescending(p => p.MEDICINE_GROUP_NUM_ORDER).ToList();
                                var dataGroups = itemOrder.GroupBy(p => p.MEDICINE_GROUP_NUM_ORDER).Select(p => p.ToList()).ToList();
                                foreach (var itemGr in dataGroups)
                                {
                                    var dtGroups = itemGr.OrderByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();
                                    _dataNews1.AddRange(dtGroups);
                                }

                                this._ExpMestMetyReqADOCommonsDuTru.AddRange(_dataNews1);
                            }
                            else if (rdo._WorkPlaceSDO.IsOrderByType == 1)
                            {
                                this._ExpMestMetyReqADOCommonsDuTru.AddRange(itemIn.OrderByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList());

                            }
                            else if (rdo._WorkPlaceSDO.IsOrderByType == 0)
                            {
                                this._ExpMestMetyReqADOCommonsDuTru.AddRange(itemIn.OrderBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(q => q.ID).ThenBy(p => p.NUMBER_H_N).ThenBy(n => n.USING_COUNT_NUMBER).ToList());

                            }
                            else if (rdo._WorkPlaceSDO.IsOrderByType == 3)
                            {

                                this._ExpMestMetyReqADOCommonsDuTru.AddRange(itemIn.OrderBy(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList());
                            }
                            else if (rdo._WorkPlaceSDO.IsOrderByType == 4)
                            {
                                this._ExpMestMetyReqADOCommonsDuTru.AddRange(ProcessSortListExpMestMetyReq(itemIn));
                            }
                        }
                    }
                    #endregion

                    #region thuốc pha truyền dự trù
                    if (dataGroupsIntructionDuTruMix != null && dataGroupsIntructionDuTruMix.Count() > 0)
                    {
                        foreach (var itemIn in dataGroupsIntructionDuTruMix)
                        {
                            if (rdo._WorkPlaceSDO.IsOrderByType == 2)
                            {
                                var itemIsMixedMains = itemIn.OrderBy(i => i.EXP_MEST_ID).OrderBy(n => n.IS_MIXED_MAIN ?? 999999).OrderByDescending(p => p.MEDICINE_GROUP_NUM_ORDER).ThenByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();

                                foreach (var itemIsMixed in itemIsMixedMains)
                                {
                                    this._MediInfusionDutru.Add(itemIsMixed);

                                    var childMixed = itemIn.Where(o => o.EXP_MEST_ID == itemIsMixed.EXP_MEST_ID && o.IS_MIXED_MAIN != 1 && o.MIXED_INFUSION == itemIsMixed.MIXED_INFUSION).OrderByDescending(p => p.MEDICINE_GROUP_NUM_ORDER).ThenByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();

                                    this._MediInfusionDutru.AddRange(childMixed);
                                }
                            }
                            else if (rdo._WorkPlaceSDO.IsOrderByType == 1)
                            {
                                var itemIsMixedMains = itemIn.OrderBy(i => i.EXP_MEST_ID).OrderBy(n => n.IS_MIXED_MAIN ?? 999999).OrderByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();

                                foreach (var itemIsMixed in itemIsMixedMains)
                                {
                                    this._MediInfusionDutru.Add(itemIsMixed);

                                    var childMixed = itemIn.Where(o => o.EXP_MEST_ID == itemIsMixed.EXP_MEST_ID && o.IS_MIXED_MAIN != 1 && o.MIXED_INFUSION == itemIsMixed.MIXED_INFUSION).OrderByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();

                                    this._MediInfusionDutru.AddRange(childMixed);
                                }
                            }
                            else if (rdo._WorkPlaceSDO.IsOrderByType == 0)
                            {

                                var itemIsMixedMains = itemIn.OrderBy(i => i.EXP_MEST_ID).OrderBy(n => n.IS_MIXED_MAIN ?? 999999).OrderBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(q => q.ID).ThenBy(p => p.NUMBER_H_N).ThenBy(n => n.USING_COUNT_NUMBER).ToList();

                                foreach (var itemIsMixed in itemIsMixedMains)
                                {
                                    this._MediInfusionDutru.Add(itemIsMixed);

                                    var childMixed = itemIn.Where(o => o.EXP_MEST_ID == itemIsMixed.EXP_MEST_ID && o.IS_MIXED_MAIN != 1 && o.MIXED_INFUSION == itemIsMixed.MIXED_INFUSION).OrderBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(q => q.ID).ThenBy(p => p.NUMBER_H_N).ThenBy(n => n.USING_COUNT_NUMBER).ToList();

                                    this._MediInfusionDutru.AddRange(childMixed);
                                }
                            }
                            else if (rdo._WorkPlaceSDO.IsOrderByType == 3)
                            {
                                var itemIsMixedMains = itemIn.OrderBy(i => i.EXP_MEST_ID).OrderBy(n => n.IS_MIXED_MAIN ?? 999999).OrderBy(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();

                                foreach (var itemIsMixed in itemIsMixedMains)
                                {
                                    this._MediInfusionDutru.Add(itemIsMixed);

                                    var childMixed = itemIn.Where(o => o.EXP_MEST_ID == itemIsMixed.EXP_MEST_ID && o.IS_MIXED_MAIN != 1 && o.MIXED_INFUSION == itemIsMixed.MIXED_INFUSION).OrderBy(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();

                                    this._MediInfusionDutru.AddRange(childMixed);
                                }
                            }
                            else if (rdo._WorkPlaceSDO.IsOrderByType == 4)
                            {
                                foreach (var itemIsMixed in itemIn)
                                {
                                    this._MediInfusionDutru.AddRange(ProcessSortListExpMestMetyReq(new List<ExpMestMetyReqADO>() { itemIsMixed }));
                                    var childMixed = itemIn.Where(o => o.EXP_MEST_ID == itemIsMixed.EXP_MEST_ID && o.IS_MIXED_MAIN != 1 && o.MIXED_INFUSION == itemIsMixed.MIXED_INFUSION).ToList();

                                    this._MediInfusionDutru.AddRange(ProcessSortListExpMestMetyReq(childMixed));
                                }
                            }
                        }
                    }
                    _MediInfusionDutru = _MediInfusionDutru.Distinct().ToList();
                    #endregion

                    #region thuốc thực hiện dự trù
                    if (dataGroupsIntructionTHDT != null && dataGroupsIntructionTHDT.Count() > 0)
                    {
                        foreach (var itemIn in dataGroupsIntructionTHDT)
                        {
                            if (rdo._WorkPlaceSDO.IsOrderByType == 2)
                            {
                                List<ExpMestMetyReqADO> _dataNews1 = new List<ExpMestMetyReqADO>();
                                var itemOrder = itemIn.OrderByDescending(p => p.MEDICINE_GROUP_NUM_ORDER).ToList();
                                var dataGroups = itemOrder.GroupBy(p => p.MEDICINE_GROUP_NUM_ORDER).Select(p => p.ToList()).ToList();
                                foreach (var itemGr in dataGroups)
                                {
                                    var dtGroups = itemGr.OrderByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();
                                    _dataNews1.AddRange(dtGroups);
                                }

                                this._ExpMestMetyReqADOCommonsTHDT.AddRange(_dataNews1);
                            }
                            else if (rdo._WorkPlaceSDO.IsOrderByType == 1)
                            {
                                this._ExpMestMetyReqADOCommonsTHDT.AddRange(itemIn.OrderByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList());

                            }
                            else if (rdo._WorkPlaceSDO.IsOrderByType == 0)
                            {
                                this._ExpMestMetyReqADOCommonsTHDT.AddRange(itemIn.OrderBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(q => q.ID).ThenBy(p => p.NUMBER_H_N).ThenBy(n => n.USING_COUNT_NUMBER).ToList());

                            }
                            else if (rdo._WorkPlaceSDO.IsOrderByType == 3)
                            {

                                this._ExpMestMetyReqADOCommonsTHDT.AddRange(itemIn.OrderBy(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList());
                            }
                            else if (rdo._WorkPlaceSDO.IsOrderByType == 4)
                            {
                                this._ExpMestMetyReqADOCommonsTHDT.AddRange(ProcessSortListExpMestMetyReq(itemIn));
                            }
                        }
                    }
                    #endregion

                    #region thuốc pha truyền thực hiện dự trù
                    if (dataGroupsIntructionTHDTMix != null && dataGroupsIntructionTHDTMix.Count() > 0)
                    {
                        foreach (var itemIn in dataGroupsIntructionTHDTMix)
                        {
                            if (rdo._WorkPlaceSDO.IsOrderByType == 2)
                            {
                                var itemIsMixedMains = itemIn.OrderBy(i => i.EXP_MEST_ID).OrderBy(n => n.IS_MIXED_MAIN ?? 999999).OrderByDescending(p => p.MEDICINE_GROUP_NUM_ORDER).ThenByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();

                                foreach (var itemIsMixed in itemIsMixedMains)
                                {
                                    this._MediInfusionTHDT.Add(itemIsMixed);

                                    var childMixed = itemIn.Where(o => o.EXP_MEST_ID == itemIsMixed.EXP_MEST_ID && o.IS_MIXED_MAIN != 1 && o.MIXED_INFUSION == itemIsMixed.MIXED_INFUSION).OrderByDescending(p => p.MEDICINE_GROUP_NUM_ORDER).ThenByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();

                                    this._MediInfusionTHDT.AddRange(childMixed);
                                }
                            }
                            else if (rdo._WorkPlaceSDO.IsOrderByType == 1)
                            {
                                var itemIsMixedMains = itemIn.OrderBy(i => i.EXP_MEST_ID).OrderBy(n => n.IS_MIXED_MAIN ?? 999999).OrderByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();

                                foreach (var itemIsMixed in itemIsMixedMains)
                                {
                                    this._MediInfusionTHDT.Add(itemIsMixed);

                                    var childMixed = itemIn.Where(o => o.EXP_MEST_ID == itemIsMixed.EXP_MEST_ID && o.IS_MIXED_MAIN != 1 && o.MIXED_INFUSION == itemIsMixed.MIXED_INFUSION).OrderByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();

                                    this._MediInfusionTHDT.AddRange(childMixed);
                                }
                            }
                            else if (rdo._WorkPlaceSDO.IsOrderByType == 0)
                            {

                                var itemIsMixedMains = itemIn.OrderBy(i => i.EXP_MEST_ID).OrderBy(n => n.IS_MIXED_MAIN ?? 999999).OrderBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(q => q.ID).ThenBy(p => p.NUMBER_H_N).ThenBy(n => n.USING_COUNT_NUMBER).ToList();

                                foreach (var itemIsMixed in itemIsMixedMains)
                                {
                                    this._MediInfusionTHDT.Add(itemIsMixed);

                                    var childMixed = itemIn.Where(o => o.EXP_MEST_ID == itemIsMixed.EXP_MEST_ID && o.IS_MIXED_MAIN != 1 && o.MIXED_INFUSION == itemIsMixed.MIXED_INFUSION).OrderBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(q => q.ID).ThenBy(p => p.NUMBER_H_N).ThenBy(n => n.USING_COUNT_NUMBER).ToList();

                                    this._MediInfusionTHDT.AddRange(childMixed);
                                }
                            }
                            else if (rdo._WorkPlaceSDO.IsOrderByType == 3)
                            {
                                var itemIsMixedMains = itemIn.OrderBy(i => i.EXP_MEST_ID).OrderBy(n => n.IS_MIXED_MAIN ?? 999999).OrderBy(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();

                                foreach (var itemIsMixed in itemIsMixedMains)
                                {
                                    this._MediInfusionTHDT.Add(itemIsMixed);

                                    var childMixed = itemIn.Where(o => o.EXP_MEST_ID == itemIsMixed.EXP_MEST_ID && o.IS_MIXED_MAIN != 1 && o.MIXED_INFUSION == itemIsMixed.MIXED_INFUSION).OrderBy(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();

                                    this._MediInfusionTHDT.AddRange(childMixed);
                                }
                            }
                            else if (rdo._WorkPlaceSDO.IsOrderByType == 4)
                            {
                                foreach (var itemIsMixed in itemIn)
                                {
                                    this._MediInfusionTHDT.AddRange(ProcessSortListExpMestMetyReq(new List<ExpMestMetyReqADO>() { itemIsMixed }));
                                    var childMixed = itemIn.Where(o => o.EXP_MEST_ID == itemIsMixed.EXP_MEST_ID && o.IS_MIXED_MAIN != 1 && o.MIXED_INFUSION == itemIsMixed.MIXED_INFUSION).ToList();

                                    this._MediInfusionTHDT.AddRange(ProcessSortListExpMestMetyReq(childMixed));
                                }
                            }
                        }
                    }
                    _MediInfusionTHDT = _MediInfusionTHDT.Distinct().ToList();
                    #endregion
                }


                #region dv cls dự trù
                if (_ServiceCLSSplits != null && _ServiceCLSSplits.Count > 0 && _ServiceReqDuTrus != null && _ServiceReqDuTrus.Count > 0)
                {
                    _ServiceClsDuTru = _ServiceCLSSplits.Where(o => _ServiceReqDuTrus.Exists(p => p.ID == o.SERVICE_REQ_ID && p.USE_TIME > p.INTRUCTION_TIME)).ToList();
                    if (_ServiceClsDuTru != null && _ServiceClsDuTru.Count > 0)
                    {
                        _ServiceClsDuTru.ForEach(o => o.USE_TIME = _ServiceReqDuTrus.FirstOrDefault(p => p.ID == o.SERVICE_REQ_ID).USE_TIME);
                    }
                }
                #endregion

                #region dv tt dự trù
                if (_TTServices != null && _TTServices.Count > 0 && _ServiceReqDuTrus != null && _ServiceReqDuTrus.Count > 0)
                {
                    _ServiceTtDuTru = _TTServices.Where(o => _ServiceReqDuTrus.Exists(p => p.ID == o.SERVICE_REQ_ID && p.USE_TIME > p.INTRUCTION_TIME)).ToList();
                    if (_ServiceTtDuTru != null && _ServiceTtDuTru.Count > 0)
                    {
                        _ServiceTtDuTru.ForEach(o => o.USE_TIME = _ServiceReqDuTrus.FirstOrDefault(p => p.ID == o.SERVICE_REQ_ID).USE_TIME);
                        _TTServices = _TTServices.Where(o => !_ServiceTtDuTru.Exists(p => p.SERVICE_ID == o.SERVICE_ID && p.SERVICE_REQ_ID == o.SERVICE_REQ_ID)).ToList();
                    }
                }
                #endregion



                #region thực hiện dv cls dự trù

                var serviceReqTracking = _ServiceReqTHDT != null && _ServiceReqTHDT.Count > 0 ? _ServiceReqTHDT.Where(o => rdo._Trackings.Exists(p => o.USED_FOR_TRACKING_ID == p.ID)).ToList() : null;
                if (_ServiceCLSSplits != null && _ServiceCLSSplits.Count > 0 && serviceReqTracking != null && serviceReqTracking.Count > 0)
                {
                    _ServiceClsTHDT = _ServiceCLSSplits.Where(o => serviceReqTracking.Exists(p => p.ID == o.SERVICE_REQ_ID)).ToList();
                    if (_ServiceClsTHDT != null && _ServiceClsTHDT.Count > 0)
                    {
                        _ServiceClsTHDT.ForEach(o => o.USE_TIME = serviceReqTracking.FirstOrDefault(p => p.ID == o.SERVICE_REQ_ID).USE_TIME);
                    }
                }
                #endregion

                #region thực hiện tt dự trù
                if (_TTServices != null && _TTServices.Count > 0 && serviceReqTracking != null && serviceReqTracking.Count > 0)
                {
                    _ServiceTtTHDT = _TTServices.Where(o => serviceReqTracking.Exists(p => p.ID == o.SERVICE_REQ_ID)).ToList();
                    if (_ServiceTtTHDT != null && _ServiceTtTHDT.Count > 0)
                    {
                        _ServiceTtTHDT.ForEach(o => o.USE_TIME = serviceReqTracking.FirstOrDefault(p => p.ID == o.SERVICE_REQ_ID).USE_TIME);
                        _TTServices = _TTServices.Where(o => !_ServiceTtTHDT.Exists(p => p.SERVICE_ID == o.SERVICE_ID && p.SERVICE_REQ_ID == o.SERVICE_REQ_ID)).ToList();
                    }
                }
                #endregion
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        private bool ProcessDataExcel()
        {
            bool success = false;
            try
            {
                Inventec.Common.FlexCellExport.ProcessSingleTag singleTag = new Inventec.Common.FlexCellExport.ProcessSingleTag();
                Inventec.Common.FlexCellExport.ProcessBarCodeTag barCodeTag = new Inventec.Common.FlexCellExport.ProcessBarCodeTag();
                Inventec.Common.FlexCellExport.ProcessObjectTag objectTag = new Inventec.Common.FlexCellExport.ProcessObjectTag();

                store.ReadTemplate(System.IO.Path.GetFullPath(fileName));
                singleTag.ProcessData(store, singleValueDictionary);
                barCodeTag.ProcessData(store, dicImage);

                Inventec.Common.Logging.LogSystem.Info("thuốc pha truyền: " + Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => _ExpMestMetyReqADOCommonsMix), _ExpMestMetyReqADOCommonsMix));
                Inventec.Common.Logging.LogSystem.Info("thuốc: " + Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => _ExpMestMetyReqADOCommons), _ExpMestMetyReqADOCommons));

                Inventec.Common.Logging.LogSystem.Info("vật tư: " + Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => _ExpMestMatyReqADOs), _ExpMestMatyReqADOs));

                Inventec.Common.Logging.LogSystem.Info("_RemedyCountADOs: " + Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => _RemedyCountADOs), _RemedyCountADOs));
                Inventec.Common.Logging.LogSystem.Info("thuốc dự trù: " + Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => _ExpMestMetyReqADOCommonsDuTru), _ExpMestMetyReqADOCommonsDuTru));
                Inventec.Common.Logging.LogSystem.Info("thuốc THDT: " + Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => _ExpMestMetyReqADOCommonsTHDT), _ExpMestMetyReqADOCommonsTHDT));
                Inventec.Common.Logging.LogSystem.Info("vật tư dự trù: " + Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => _ExpMestMatyReqADOsDuTru), _ExpMestMatyReqADOsDuTru));
                Inventec.Common.Logging.LogSystem.Info("vật tư THDT: " + Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => _ExpMestMatyReqADOsTHDT), _ExpMestMetyReqADOCommonsTHDT));
                Inventec.Common.Logging.LogSystem.Info(Inventec.Common.Logging.LogUtil.TraceData("thuốc pha truyền dự trù: ", _MediInfusionDutru));
                Inventec.Common.Logging.LogSystem.Info(Inventec.Common.Logging.LogUtil.TraceData("thuốc pha truyền THDT: ", _MediInfusionTHDT));


                var _MedicinesSorted = ProcessSortListExpMestMetyReq(_ExpMestMetyReqADOCommons) ?? new List<ExpMestMetyReqADO>();
                var _MedicinesDuTruSorted = ProcessSortListExpMestMetyReq(_ExpMestMetyReqADOCommonsDuTru) ?? new List<ExpMestMetyReqADO>();

                objectTag.AddObjectData(store, "Medicines", _MedicinesSorted);
                objectTag.AddObjectData(store, "MedicinesInfusion", ProcessSortListExpMestMetyReq(_ExpMestMetyReqADOCommonsMix) ?? new List<ExpMestMetyReqADO>());
                objectTag.AddObjectData(store, "MedicinesDuTru", _MedicinesDuTruSorted);
                objectTag.AddObjectData(store, "MedicinesTHDT", ProcessSortListExpMestMetyReq(_ExpMestMetyReqADOCommonsTHDT) ?? new List<ExpMestMetyReqADO>());

                //Viec 26771: tach thuoc dieu tri / thuoc cap ve (mang don ve) cho template, giu nguyen thu tu sap xep
                objectTag.AddObjectData(store, "MedicinesTreatment", _MedicinesSorted.Where(o => o.IS_HOME_PRES != 1).ToList());
                objectTag.AddObjectData(store, "MedicinesHomePres", _MedicinesSorted.Where(o => o.IS_HOME_PRES == 1).ToList());
                objectTag.AddObjectData(store, "MedicinesDuTruTreatment", _MedicinesDuTruSorted.Where(o => o.IS_HOME_PRES != 1).ToList());
                objectTag.AddObjectData(store, "MedicinesDuTruHomePres", _MedicinesDuTruSorted.Where(o => o.IS_HOME_PRES == 1).ToList());
                objectTag.AddObjectData(store, "MediInfusionDutru", ProcessSortListExpMestMetyReq(_MediInfusionDutru) ?? new List<ExpMestMetyReqADO>());
                objectTag.AddObjectData(store, "MediInfusionTHDT", ProcessSortListExpMestMetyReq(_MediInfusionTHDT) ?? new List<ExpMestMetyReqADO>());

                objectTag.AddObjectData(store, "ServiceReq", lstServiceReqs ?? new List<HIS_SERVICE_REQ>());
                objectTag.AddObjectData(store, "ServiceReqDuTru", _ServiceReqDuTrus ?? new List<HIS_SERVICE_REQ>());
                objectTag.AddObjectData(store, "ServiceReqTHDT", _ServiceReqTHDT ?? new List<HIS_SERVICE_REQ>());

                objectTag.AddObjectData(store, "TrackingADOs", this._Mps000062ADOs);
                //Viec 56831 - duong A: dung tung dong in SAU KHI moi nguon du lieu da san sang
                //(danh sach du tru / thuc hien du tru duoc dung o buoc sau vong lap tracking)
                BuildAllPrintRows();
                objectTag.AddObjectData(store, "PrintRows", this._PrintRows);   //Viec 56831 - duong A
                objectTag.AddObjectData(store, "RemedyCount", this._RemedyCountADOs);

                objectTag.AddObjectData(store, "Materials", this._ExpMestMatyReqADOs);
                objectTag.AddObjectData(store, "MaterialsDuTru", this._ExpMestMatyReqADOsDuTru);
                objectTag.AddObjectData(store, "MaterialsTHDT", this._ExpMestMatyReqADOsTHDT);
                //V+ 175853 
                objectTag.AddObjectData(store, "ServiceReqMety", ProcessSortListServiceReqMety(this._ServiceReqMetyADOs));
                objectTag.AddObjectData(store, "ServiceReqMaty", this._ServiceReqMatyADOs);
                objectTag.AddObjectData(store, "ServiceCLS", this._ServiceCLSs);
                objectTag.AddObjectData(store, "ServiceCLSOrder", this._ServiceCLSOrders);
                objectTag.AddObjectData(store, "ServiceCLSSplitXN", this._ServiceCLSSplitXNs);
                objectTag.AddObjectData(store, "CARE", rdo._Cares);
                objectTag.AddObjectData(store, "CareDetail", rdo._CareDetails);
                objectTag.AddObjectData(store, "MedicalInstruction", this._MedicalInstructions);
                objectTag.AddObjectData(store, "Bloods", this._Bloods);
                objectTag.AddObjectData(store, "ExamServices", this._ExamServices);
                objectTag.AddObjectData(store, "TTServices", this._TTServices);

                objectTag.AddObjectData(store, "ServiceCLSDuTru", this._ServiceClsDuTru);
                objectTag.AddObjectData(store, "ServiceCLSTHDT", this._ServiceClsTHDT);
                objectTag.AddObjectData(store, "TTServicesDuTru", this._ServiceTtDuTru);
                objectTag.AddObjectData(store, "TTServicesTHDT", this._ServiceTtTHDT);
                //TH
                objectTag.AddObjectData(store, "ImpMestMedicine", this._ImpMestMedicineADOs);
                objectTag.AddObjectData(store, "ImpMestMaterial", this._ImpMestMaterialADOs);
                objectTag.AddObjectData(store, "ImpMestBlood", this._ImpMestBloodADOs);
                objectTag.AddObjectData(store, "MedicineLines", this.MedicineLineADOs);

                objectTag.SetUserFunction(store, "FuncMergeData", new CalculateMergerData() { _Mps000062ADOs = this._Mps000062ADOs });

                //suat an
                objectTag.AddObjectData(store, "Ration", this._SereServRationADO);

                objectTag.AddRelationship(store, "TrackingADOs", "MedicineLines", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "MedicineLines", "Medicines", "ID", "MEDICINE_LINE_ID");
                objectTag.AddRelationship(store, "MedicineLines", "RemedyCount", "ID", "MEDICINE_LINE_ID");
                objectTag.AddRelationship(store, "MedicineLines", "MedicinesInfusion", "ID", "MEDICINE_LINE_ID");
                //objectTag.AddRelationship(store, "MedicineLines", "MedicinesDuTru", "ID", "MEDICINE_LINE_ID");
                //objectTag.AddRelationship(store, "MedicineLines", "MedicinesTHDT", "ID", "MEDICINE_LINE_ID");

                objectTag.AddRelationship(store, "TrackingADOs", "RemedyCount", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "RemedyCount", "Medicines", "EXP_MEST_ID", "EXP_MEST_ID");
                objectTag.AddRelationship(store, "RemedyCount", "MedicinesInfusion", "EXP_MEST_ID", "EXP_MEST_ID");
                //objectTag.AddRelationship(store, "RemedyCount", "MedicinesDuTru", "EXP_MEST_ID", "EXP_MEST_ID");
                //objectTag.AddRelationship(store, "RemedyCount", "MedicinesTHDT", "EXP_MEST_ID", "EXP_MEST_ID");

                //objectTag.AddRelationship(store, "RemedyCount", "Medicines", "MEDICINE_LINE_ID", "MEDICINE_LINE_ID");

                objectTag.AddRelationship(store, "ServiceReq", "Medicines", "ID", "TDL_SERVICE_REQ_ID");
                objectTag.AddRelationship(store, "ServiceReq", "MedicinesInfusion", "ID", "TDL_SERVICE_REQ_ID");
                objectTag.AddRelationship(store, "ServiceReqDuTru", "MedicinesDuTru", "ID", "TDL_SERVICE_REQ_ID");
                objectTag.AddRelationship(store, "ServiceReqDuTru", "MaterialsDuTru", "ID", "TDL_SERVICE_REQ_ID");
                objectTag.AddRelationship(store, "ServiceReqDuTru", "MediInfusionDutru", "ID", "TDL_SERVICE_REQ_ID");
                objectTag.AddRelationship(store, "ServiceReqTHDT", "MedicinesTHDT", "ID", "TDL_SERVICE_REQ_ID");
                objectTag.AddRelationship(store, "ServiceReqTHDT", "MaterialsTHDT", "ID", "TDL_SERVICE_REQ_ID");
                objectTag.AddRelationship(store, "ServiceReqTHDT", "MediInfusionTHDT", "ID", "TDL_SERVICE_REQ_ID");

                objectTag.AddRelationship(store, "TrackingADOs", "ServiceReqMety", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "ServiceReqMaty", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "ServiceCLS", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "ServiceCLSOrder", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "ServiceCLSSplitXN", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "Bloods", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "ExamServices", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "TTServices", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "CARE", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "CareDetail", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "ServiceCLSDuTru", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "ServiceCLSTHDT", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "TTServicesDuTru", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "TTServicesTHDT", "ID", "TRACKING_ID");

                objectTag.AddRelationship(store, "TrackingADOs", "Medicines", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "Materials", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "MedicinesInfusion", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "MaterialsDuTru", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "MedicinesDuTru", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "MediInfusionDutru", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "MedicinesTHDT", "ID", "USED_FOR_TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "MaterialsTHDT", "ID", "USED_FOR_TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "MediInfusionTHDT", "ID", "USED_FOR_TRACKING_ID");

                //Viec 26771: relationship cho cac bang tach thuoc dieu tri / thuoc cap ve (mirror cua Medicines va MedicinesDuTru)
                objectTag.AddRelationship(store, "MedicineLines", "MedicinesTreatment", "ID", "MEDICINE_LINE_ID");
                objectTag.AddRelationship(store, "MedicineLines", "MedicinesHomePres", "ID", "MEDICINE_LINE_ID");
                objectTag.AddRelationship(store, "RemedyCount", "MedicinesTreatment", "EXP_MEST_ID", "EXP_MEST_ID");
                objectTag.AddRelationship(store, "RemedyCount", "MedicinesHomePres", "EXP_MEST_ID", "EXP_MEST_ID");
                objectTag.AddRelationship(store, "ServiceReq", "MedicinesTreatment", "ID", "TDL_SERVICE_REQ_ID");
                objectTag.AddRelationship(store, "ServiceReq", "MedicinesHomePres", "ID", "TDL_SERVICE_REQ_ID");
                objectTag.AddRelationship(store, "ServiceReqDuTru", "MedicinesDuTruTreatment", "ID", "TDL_SERVICE_REQ_ID");
                objectTag.AddRelationship(store, "ServiceReqDuTru", "MedicinesDuTruHomePres", "ID", "TDL_SERVICE_REQ_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "MedicinesTreatment", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "MedicinesHomePres", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "MedicinesDuTruTreatment", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "MedicinesDuTruHomePres", "ID", "TRACKING_ID");

                objectTag.AddRelationship(store, "TrackingADOs", "MedicalInstruction", "ID", "TRACKING_ID");

                objectTag.AddRelationship(store, "TrackingADOs", "ImpMestMedicine", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "ImpMestMaterial", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "ImpMestBlood", "ID", "TRACKING_ID");

                objectTag.AddRelationship(store, "TrackingADOs", "ServiceReq", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "ServiceReqDuTru", "ID", "TRACKING_ID");
                objectTag.AddRelationship(store, "TrackingADOs", "ServiceReqTHDT", "ID", "USED_FOR_TRACKING_ID");

                success = true;
            }
            catch (Exception ex)
            {
                success = false;
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            return success;
        }
        private List<ExpMestMedicineADO> ProcessSortListExpMestMedicine(List<ExpMestMedicineADO> expMestMedicine)
        {
            List<ExpMestMedicineADO> data = new List<ExpMestMedicineADO>();
            if (expMestMedicine == null)
                return data;
            try
            {
                if (rdo._WorkPlaceSDO.IsOrderByType == 4 && expMestMedicine != null && expMestMedicine.Count > 0)
                {
                    var medicinegroups = HIS.Desktop.LocalStorage.BackendData.BackendDataWorker.Get<HIS_MEDICINE_GROUP>();
                    foreach (var current in expMestMedicine)
                    {
                        ExpMestMedicineADO ado = new ExpMestMedicineADO();
                        Inventec.Common.Mapper.DataObjectMapper.Map<ExpMestMedicineADO>(ado, current);
                        var mediType = rdo._MedicineTypes.FirstOrDefault(o => o.ID == current.TDL_MEDICINE_TYPE_ID);
                        if (rdo.MedicineLine != null && rdo.MedicineLine.Count > 0)
                        {
                            var mediLine = rdo.MedicineLine.FirstOrDefault(o => o.ID == mediType.MEDICINE_LINE_ID);
                            if (mediLine != null)
                            {
                                current.NUM_ORDER_MEDICINE_LINE = mediLine.NUM_ORDER ?? 0;
                                current.MEDICINE_LINE_NAME = mediLine.MEDICINE_LINE_NAME;
                            }
                            var mediUf = rdo._MedicineUseForms.FirstOrDefault(o => o.ID == mediType.MEDICINE_USE_FORM_ID);
                            if (mediUf != null)
                            {
                                current.NUM_ORDER_MEDICINE_USE_FORM = mediUf.NUM_ORDER ?? 0;
                                current.MEDICINE_USE_FORM_NAME = mediUf.MEDICINE_USE_FORM_NAME;
                            }
                            var mediG = medicinegroups.FirstOrDefault(o => o.ID == mediType.MEDICINE_GROUP_ID);
                            if (mediG != null)
                            {
                                current.NUM_ORDER_MEDICINE_GROUP = mediG.NUM_ORDER ?? 0;
                                current.MEDICINE_GROUP_NAME = mediG.MEDICINE_GROUP_NAME;
                            }
                            var dosaForm = rdo.DosageForm.FirstOrDefault(o => o.DOSAGE_FORM_NAME == mediType.DOSAGE_FORM);
                            if (dosaForm != null)
                            {
                                current.NUM_ORDER_DOSAGE_FORM = dosaForm.NUM_ORDER ?? 0;
                                current.DOSAGE_FORM_NAME = dosaForm.DOSAGE_FORM_NAME;
                            }
                        }
                        data.Add(ado);
                    }
                    data = data.OrderByDescending(o => o.NUM_ORDER_MEDICINE_LINE ?? -1).ThenByDescending(o => o.NUM_ORDER_MEDICINE_USE_FORM ?? -1).ThenByDescending(o => o.NUM_ORDER_MEDICINE_GROUP ?? -1).ThenByDescending(o => o.NUM_ORDER_DOSAGE_FORM ?? -1).ThenBy(o => o.NUM_ORDER).ToList();
                }
                else
                    data = expMestMedicine;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            return data;
        }
        private List<ImpMestMedicineADO> ProcessSortListImpMestMedicine(List<ImpMestMedicineADO> impMestMedicine)
        {
            List<ImpMestMedicineADO> data = new List<ImpMestMedicineADO>();
            if (impMestMedicine == null)
                return data;
            try
            {
                if (impMestMedicine != null && impMestMedicine.Count > 0)
                {
                    var medicinegroups = HIS.Desktop.LocalStorage.BackendData.BackendDataWorker.Get<HIS_MEDICINE_GROUP>();
                    foreach (var current in impMestMedicine)
                    {
                        ImpMestMedicineADO ado = new ImpMestMedicineADO();
                        Inventec.Common.Mapper.DataObjectMapper.Map<ImpMestMedicineADO>(ado, current);
                        var mediType = rdo._MedicineTypes.FirstOrDefault(o => o.ID == current.MEDICINE_TYPE_ID);
                        if (rdo.MedicineLine != null && rdo.MedicineLine.Count > 0)
                        {
                            var mediLine = rdo.MedicineLine.FirstOrDefault(o => o.ID == mediType.MEDICINE_LINE_ID);
                            if (mediLine != null)
                            {
                                ado.NUM_ORDER_MEDICINE_LINE = mediLine.NUM_ORDER ?? 0;
                                ado.MEDICINE_LINE_NAME = mediLine.MEDICINE_LINE_NAME;
                            }
                            var mediUf = rdo._MedicineUseForms.FirstOrDefault(o => o.ID == mediType.MEDICINE_USE_FORM_ID);
                            if (mediUf != null)
                            {
                                ado.NUM_ORDER_MEDICINE_USE_FORM = mediUf.NUM_ORDER ?? 0;
                                ado.MEDICINE_USE_FORM_NAME = mediUf.MEDICINE_USE_FORM_NAME;
                            }
                            var mediG = medicinegroups.FirstOrDefault(o => o.ID == mediType.MEDICINE_GROUP_ID);
                            if (mediG != null)
                            {
                                ado.NUM_ORDER_MEDICINE_GROUP = mediG.NUM_ORDER ?? 0;
                                ado.MEDICINE_GROUP_NAME = mediG.MEDICINE_GROUP_NAME;
                            }
                            var dosaForm = rdo.DosageForm.FirstOrDefault(o => o.DOSAGE_FORM_NAME == mediType.DOSAGE_FORM);
                            if (dosaForm != null)
                            {
                                ado.NUM_ORDER_DOSAGE_FORM = dosaForm.NUM_ORDER ?? 0;
                                ado.DOSAGE_FORM_NAME = dosaForm.DOSAGE_FORM_NAME;
                            }
                        }
                        data.Add(ado);
                    }
                    switch (rdo._WorkPlaceSDO.IsOrderByType)
                    {
                        case 1:
                            data = data.OrderByDescending(o => o.NUM_ORDER_MEDICINE_USE_FORM ?? -1).ThenBy(o => o.INTRUCTION_TIME_OLD ?? Int64.MaxValue).ToList();
                            break;
                        case 2:
                            data = data.OrderByDescending(o => o.NUM_ORDER_MEDICINE_GROUP ?? -1).ThenByDescending(o => o.NUM_ORDER_MEDICINE_USE_FORM).ThenBy(o => o.INTRUCTION_TIME_OLD ?? Int64.MaxValue).ToList();
                            break;
                        case 3:
                            data = data.OrderBy(o => o.NUM_ORDER_MEDICINE_USE_FORM ?? -1).ThenBy(o => o.INTRUCTION_TIME_OLD ?? Int64.MaxValue).ToList();
                            break;
                        case 4:
                            data = data.OrderByDescending(o => o.NUM_ORDER_MEDICINE_LINE ?? -1).ThenByDescending(o => o.NUM_ORDER_MEDICINE_USE_FORM ?? -1).ThenByDescending(o => o.NUM_ORDER_MEDICINE_GROUP ?? -1).ThenByDescending(o => o.NUM_ORDER_DOSAGE_FORM ?? -1).ThenBy(o => o.NUM_ORDER).ToList();
                            break;
                        default:
                            break;
                    }
                }
                else
                    data = impMestMedicine;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            return data;
        }

        private List<ServiceReqMetyADO> ProcessSortListServiceReqMety(List<ServiceReqMetyADO> serviceReqMeties)
        {
            List<ServiceReqMetyADO> data = new List<ServiceReqMetyADO>();
            if (serviceReqMeties == null)
                return data;
            try
            {
                if (rdo._WorkPlaceSDO.IsOrderByType == 4 && serviceReqMeties != null && serviceReqMeties.Count > 0)
                {
                    var medicinegroups = HIS.Desktop.LocalStorage.BackendData.BackendDataWorker.Get<HIS_MEDICINE_GROUP>();
                    foreach (var current in serviceReqMeties)
                    {
                        ServiceReqMetyADO ado = new ServiceReqMetyADO();
                        Inventec.Common.Mapper.DataObjectMapper.Map<ServiceReqMetyADO>(ado, current);
                        var mediType = rdo._MedicineTypes.FirstOrDefault(o => o.ID == ado.MEDICINE_TYPE_ID);
                        if (rdo.MedicineLine != null && rdo.MedicineLine.Count > 0)
                        {
                            var mediLine = rdo.MedicineLine.FirstOrDefault(o => o.ID == mediType.MEDICINE_LINE_ID);
                            if (mediLine != null)
                            {
                                ado.NUM_ORDER_MEDICINE_LINE = mediLine.NUM_ORDER ?? 0;
                                ado.MEDICINE_LINE_NAME = mediLine.MEDICINE_LINE_NAME;
                            }
                        }
                        if (rdo._MedicineUseForms != null && rdo._MedicineUseForms.Count > 0)
                        {
                            var mediUf = rdo._MedicineUseForms.FirstOrDefault(o => o.ID == mediType.MEDICINE_USE_FORM_ID);
                            if (mediUf != null)
                            {
                                ado.NUM_ORDER_MEDICINE_USE_FORM = mediUf.NUM_ORDER ?? 0;
                                ado.MEDICINE_USE_FORM_NAME = mediUf.MEDICINE_USE_FORM_NAME;
                            }
                        }
                        if (medicinegroups != null && medicinegroups.Count > 0)
                        {
                            var mediG = medicinegroups.FirstOrDefault(o => o.ID == mediType.MEDICINE_GROUP_ID);
                            if (mediG != null)
                            {
                                ado.NUM_ORDER_MEDICINE_GROUP = mediG.NUM_ORDER ?? 0;
                                ado.MEDICINE_GROUP_NAME = mediG.MEDICINE_GROUP_NAME;
                            }
                        }

                        if (rdo.DosageForm != null && rdo.DosageForm.Count > 0)
                        {
                            var dosaForm = rdo.DosageForm.FirstOrDefault(o => o.DOSAGE_FORM_NAME == mediType.DOSAGE_FORM);
                            if (dosaForm != null)
                            {
                                ado.NUM_ORDER_DOSAGE_FORM = dosaForm.NUM_ORDER ?? 0;
                                ado.DOSAGE_FORM_NAME = dosaForm.DOSAGE_FORM_NAME;
                            }
                        }
                        data.Add(ado);
                    }
                    data = data.OrderByDescending(o => o.NUM_ORDER_MEDICINE_LINE ?? -1).ThenByDescending(o => o.NUM_ORDER_MEDICINE_USE_FORM ?? -1).ThenByDescending(o => o.NUMBER_BY_GROUP ?? -1).ThenByDescending(o => o.NUM_ORDER_DOSAGE_FORM ?? -1).ThenBy(o => o.NUM_ORDER).ToList();
                }
                else
                    data = serviceReqMeties;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            return data;
        }

        private List<ExpMestMetyReqADO> ProcessSortListExpMestMetyReq(List<ExpMestMetyReqADO> lstExpMest)
        {
            List<ExpMestMetyReqADO> data = new List<ExpMestMetyReqADO>();
            if (lstExpMest == null)
                return data;
            try
            {
                if (rdo._WorkPlaceSDO.IsOrderByType == 4 && lstExpMest != null && lstExpMest.Count > 0)
                {
                    var medicinegroups = HIS.Desktop.LocalStorage.BackendData.BackendDataWorker.Get<HIS_MEDICINE_GROUP>();
                    foreach (var current in lstExpMest)
                    {
                        ExpMestMetyReqADO ado = new ExpMestMetyReqADO();
                        Inventec.Common.Mapper.DataObjectMapper.Map<ExpMestMetyReqADO>(ado, current);
                        var mediType = rdo._MedicineTypes.FirstOrDefault(o => o.ID == ado.TDL_MEDICINE_TYPE_ID);
                        if (rdo.MedicineLine != null && rdo.MedicineLine.Count > 0)
                        {
                            var mediLine = rdo.MedicineLine.FirstOrDefault(o => o.ID == mediType.MEDICINE_LINE_ID);
                            if (mediLine != null)
                            {
                                ado.NUM_ORDER_MEDICINE_LINE = mediLine.NUM_ORDER ?? 0;
                                ado.MEDICINE_LINE_NAME = mediLine.MEDICINE_LINE_NAME;
                            }
                        }
                        if (rdo._MedicineUseForms != null && rdo._MedicineUseForms.Count > 0)
                        {
                            var mediUf = rdo._MedicineUseForms.FirstOrDefault(o => o.ID == mediType.MEDICINE_USE_FORM_ID);
                            if (mediUf != null)
                            {
                                ado.NUM_ORDER_MEDICINE_USE_FORM = mediUf.NUM_ORDER ?? 0;
                                ado.MEDICINE_USE_FORM_NAME = mediUf.MEDICINE_USE_FORM_NAME;
                            }
                        }
                        if (medicinegroups != null && medicinegroups.Count > 0)
                        {
                            var mediG = medicinegroups.FirstOrDefault(o => o.ID == mediType.MEDICINE_GROUP_ID);
                            if (mediG != null)
                            {
                                ado.NUM_ORDER_MEDICINE_GROUP = mediG.NUM_ORDER ?? 0;
                                ado.MEDICINE_GROUP_NAME = mediG.MEDICINE_GROUP_NAME;
                            }
                        }

                        if (rdo.DosageForm != null && rdo.DosageForm.Count > 0)
                        {
                            var dosaForm = rdo.DosageForm.FirstOrDefault(o => o.DOSAGE_FORM_NAME == mediType.DOSAGE_FORM);
                            if (dosaForm != null)
                            {
                                ado.NUM_ORDER_DOSAGE_FORM = dosaForm.NUM_ORDER ?? 0;
                                ado.DOSAGE_FORM_NAME = dosaForm.DOSAGE_FORM_NAME;
                            }
                        }
                        data.Add(ado);
                    }
                    data = data.OrderByDescending(o => o.NUM_ORDER_MEDICINE_LINE ?? -1).ThenByDescending(o => o.NUM_ORDER_MEDICINE_USE_FORM ?? -1).ThenByDescending(o => o.NUM_ORDER_MEDICINE_GROUP ?? -1).ThenByDescending(o => o.NUM_ORDER_DOSAGE_FORM ?? -1).ThenBy(o => o.NUM_ORDER).ToList();
                }
                else
                    data = lstExpMest;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            return data;
        }

        private bool ProcessDataXtraReport()
        {
            bool success = false;
            try
            {
                Inventec.Common.XtraReportExport.ProcessSingleTag singleTag = new Inventec.Common.XtraReportExport.ProcessSingleTag();
                Inventec.Common.XtraReportExport.ProcessObjectTag objectTag = new Inventec.Common.XtraReportExport.ProcessObjectTag();

                mps000062ADOExt.Mps000062ADOs = (from m in this._Mps000062ADOs select new Mps000062ExtADO(m)).ToList();

                int itemIndex = 0;

                var users = (mps000062ADOExt.Mps000062ADOs != null && mps000062ADOExt.Mps000062ADOs.Count > 0) ? BackendDataWorker.Get<ACS.EFMODEL.DataModels.ACS_USER>() : null;

                //Inventec.Common.Logging.LogSystem.Warn("dữ liệu mobaImpMests-1: " + Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => mobaImpMests), mobaImpMests));

                foreach (var item in mps000062ADOExt.Mps000062ADOs)
                {
                    if (!String.IsNullOrEmpty(item.PART_EXAM_EYE_TENSION_LEFT) && Inventec.Common.TypeConvert.Parse.ToDecimal(item.PART_EXAM_EYE_TENSION_LEFT) > 0)
                    {
                        item.PART_EXAM_EYE_TENSION_LEFT += "mmHg";
                    }
                    if (!String.IsNullOrEmpty(item.PART_EXAM_EYE_TENSION_RIGHT) && Inventec.Common.TypeConvert.Parse.ToDecimal(item.PART_EXAM_EYE_TENSION_RIGHT) > 0)
                    {
                        item.PART_EXAM_EYE_TENSION_RIGHT += "mmHg";
                    }
                    if (!String.IsNullOrEmpty(item.PART_EXAM_EYESIGHT_LEFT) && Inventec.Common.TypeConvert.Parse.ToDecimal(item.PART_EXAM_EYESIGHT_LEFT) > 0)
                    {
                        item.PART_EXAM_EYESIGHT_LEFT += "/10";
                    }
                    if (!String.IsNullOrEmpty(item.PART_EXAM_EYESIGHT_RIGHT) && Inventec.Common.TypeConvert.Parse.ToDecimal(item.PART_EXAM_EYESIGHT_RIGHT) > 0)
                    {
                        item.PART_EXAM_EYESIGHT_RIGHT += "/10";
                    }
                    if (!String.IsNullOrEmpty(item.PART_EXAM_EYESIGHT_GLASS_LEFT) && Inventec.Common.TypeConvert.Parse.ToDecimal(item.PART_EXAM_EYESIGHT_GLASS_LEFT) > 0)
                    {
                        item.PART_EXAM_EYESIGHT_GLASS_LEFT += "/10";
                    }
                    if (!String.IsNullOrEmpty(item.PART_EXAM_EYESIGHT_GLASS_RIGHT) && Inventec.Common.TypeConvert.Parse.ToDecimal(item.PART_EXAM_EYESIGHT_GLASS_RIGHT) > 0)
                    {
                        item.PART_EXAM_EYESIGHT_GLASS_RIGHT += "/10";
                    }

                    var medicines = _ExpMestMetyReqADOCommons != null && _ExpMestMetyReqADOCommons.Count > 0 ? _ExpMestMetyReqADOCommons.Where(o => o.TRACKING_ID == item.ID).ToList() : null;

                    if (medicines == null)
                    {
                        medicines = new List<ExpMestMetyReqADO>();
                    }

                    var medicine_Merges = this._ExpMestMetyReqADOCommons_Merge != null && _ExpMestMetyReqADOCommons_Merge.Count > 0 ? _ExpMestMetyReqADOCommons_Merge.Where(o => o.TRACKING_ID == item.ID).ToList() : null;

                    if (medicine_Merges == null)
                    {
                        medicine_Merges = new List<ExpMestMetyReqADO>();
                    }

                    //ServiceReqMety
                    var listServiceReqMetyADOs = this._ServiceReqMetyADOs != null && this._ServiceReqMetyADOs.Count > 0 ? this._ServiceReqMetyADOs.Where(o => o.TRACKING_ID == item.ID && o.USE_TIME == null).ToList() : null;

                    if (listServiceReqMetyADOs != null && listServiceReqMetyADOs.Count > 0)
                    {
                        foreach (var item1 in listServiceReqMetyADOs)
                        {
                            medicines.Insert(medicines.Count, new ExpMestMetyReqADO()
                            {
                                MEDICINE_TYPE_NAME = (item1.MEDICINE_TYPE_NAME + " (Tự túc)"),
                                AMOUNT = item1.AMOUNT,
                                MEDICINE_USE_FORM_NAME = item1.MEDICINE_USE_FORM_NAME,
                                MEDICINE_USE_FORM_ID = item1.MEDICINE_USE_FORM_ID,
                                TUTORIAL = item1.TUTORIAL,
                                NUM_ORDER = item1.NUM_ORDER,
                                SERVICE_UNIT_NAME = String.IsNullOrEmpty(item1.SERVICE_UNIT_NAME) ? item1.UNIT_NAME : item1.SERVICE_UNIT_NAME,
                                TRACKING_ID = item1.TRACKING_ID,
                                DAY_COUNT = item1.DAY_COUNT,
                                INTRUCTION_TIME_STR = item1.INTRUCTION_TIME_STR,
                                NUMBER_H_N = rdo._WorkPlaceSDO.UsedDayCountingOutStockOption == 1 ? item1.NUMBER_BY_GROUP : null,
                                NUMBER_BY_TYPE = rdo._WorkPlaceSDO.UsedDayCountingOutStockOption == 1 ? item1.NUMBER_BY_TYPE_IN_OUT : null,
                                TDL_MEDICINE_TYPE_ID = item1.MEDICINE_TYPE_ID,
                                HTU_TEXT = item1.HTU_TEXT,
                                MEDICINE_GROUP_ID = item1.MEDICINE_GROUP_ID,
                                ACTIVE_INGR_BHYT_CODE = item1.ACTIVE_INGR_BHYT_CODE,
                                ACTIVE_INGR_BHYT_NAME = item1.ACTIVE_INGR_BHYT_NAME
                            });

                            medicine_Merges.Insert(medicine_Merges.Count, new ExpMestMetyReqADO()
                            {
                                MEDICINE_TYPE_NAME = (item1.MEDICINE_TYPE_NAME + " (Tự túc)"),
                                AMOUNT = item1.AMOUNT,
                                MEDICINE_USE_FORM_NAME = item1.MEDICINE_USE_FORM_NAME,
                                MEDICINE_USE_FORM_ID = item1.MEDICINE_USE_FORM_ID,
                                TUTORIAL = item1.TUTORIAL,
                                NUM_ORDER = item1.NUM_ORDER,
                                SERVICE_UNIT_NAME = String.IsNullOrEmpty(item1.SERVICE_UNIT_NAME) ? item1.UNIT_NAME : item1.SERVICE_UNIT_NAME,
                                TRACKING_ID = item1.TRACKING_ID,
                                DAY_COUNT = item1.DAY_COUNT,
                                INTRUCTION_TIME_STR = item1.INTRUCTION_TIME_STR,
                                INTRUCTION_DATE = item1.INTRUCTION_DATE,
                                NUMBER_H_N = rdo._WorkPlaceSDO.UsedDayCountingOutStockOption == 1 ? item1.NUMBER_BY_GROUP : null,
                                NUMBER_BY_TYPE = rdo._WorkPlaceSDO.UsedDayCountingOutStockOption == 1 ? item1.NUMBER_BY_TYPE_IN_OUT : null,
                                TDL_MEDICINE_TYPE_ID = item1.MEDICINE_TYPE_ID,
                                HTU_TEXT = item1.HTU_TEXT
                            });
                        }   
                    }

                    if (medicine_Merges != null && medicine_Merges.Count > 0)
                    {
                        item.MEDICINES_MERGE___DATA = "";
                        item.MEDICINES_MERGE_HTU___DATA = "";
                        item.MEDICINES_MERGE_DATE___DATA = "";
                        item.MEDICINES_MERGE_DATE_HTU___DATA = "";
                        //Viec 26771: tach thuoc dieu tri / thuoc cap ve cho field merge HTU
                        item.MEDICINES_MERGE_HTU_TREATMENT___DATA = "";
                        item.MEDICINES_MERGE_HTU_HOME_PRES___DATA = "";
                        long intructionTimeMergeTreatment26771 = 0;
                        int demMergeTreatment26771 = 0;
                        int demMergeHomePres26771 = 0;
                        int countMergeTreatment26771 = medicine_Merges.Count(o => o.IS_HOME_PRES != 1);
                        int countMergeHomePres26771 = medicine_Merges.Count(o => o.IS_HOME_PRES == 1);
                        int dem = 0;
                        long IntructionTime = 0;

                        List<ExpMestMetyReqADO> MMDataSort = new List<ExpMestMetyReqADO>();
                        foreach (var medi in medicine_Merges)
                        {
                            string s1 = "";

                            if (!String.IsNullOrEmpty(medi.MEDICINE_TYPE_CODE) && rdo._WorkPlaceSDO.UsedDayCountingOutStockOption == 1)
                            {
                                medi.NUMBER_H_N = medi.NUMBER_BY_GROUP;
                                medi.NUMBER_BY_TYPE = medi.NUMBER_BY_TYPE_IN_OUT;
                            }

                            s1 += GetUsedDayCounting(medi);
                            if ((medi.REMEDY_COUNT ?? 0) == 0)
                            {
                                s1 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(" " + medi.MEDICINE_TYPE_NAME, FontStyle.Bold);
                            }
                            else
                            {
                                s1 += " " + medi.MEDICINE_TYPE_NAME;
                            }

                            if (medi.IS_MIXED_MAIN != 1 && medi.MIXED_INFUSION > 0)
                            {
                                var MediMixMain = medicine_Merges.FirstOrDefault(o => o.EXP_MEST_ID == medi.EXP_MEST_ID && o.MIXED_INFUSION == medi.MIXED_INFUSION && o.IS_MIXED_MAIN == 1);
                                if (MediMixMain != null)
                                {
                                    s1 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br) + "(" + MediMixMain.MEDICINE_TYPE_NAME + ")";
                                }
                            }

                            decimal? amount = 0;
                            string strAmount = "";
                            if ((medi.REMEDY_COUNT ?? 0) > 0)
                            {
                                amount = medi.Amount_By_Remedy_Count;
                            }
                            else if (medi.AMOUNT > 0)
                            {
                                amount = medi.AMOUNT;
                            }

                            if (medi.MEDICINE_GROUP_ID == IMSys.DbConfig.HIS_RS.HIS_MEDICINE_GROUP.ID__GN || medi.MEDICINE_GROUP_ID == IMSys.DbConfig.HIS_RS.HIS_MEDICINE_GROUP.ID__HT)//GayNghien..2.4 //HuongThan..2.5
                            {
                                strAmount = ((amount >= 1 && amount < 10) ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) : Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) + "") + " (" + Inventec.Common.String.Convert.CurrencyToVneseString(Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0)) + ")";
                            }
                            else //if (medi.TYPE_ID == 5)
                            {
                                strAmount = ((amount >= 1 && amount < 10) ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) : Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) + "");
                            }
                            //else
                            //    strAmount = Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0);

                            string s2 = strAmount + " " + medi.SERVICE_UNIT_NAME;
                            string dataRepx = "";
                            if (IntructionTime != medi.INTRUCTION_TIME)
                            {
                                IntructionTime = medi.INTRUCTION_TIME;
                                item.MEDICINES_MERGE___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Ngày sử dụng: " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(medi.INTRUCTION_TIME), FontStyle.Bold);
                                item.MEDICINES_MERGE_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Ngày sử dụng: " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(medi.INTRUCTION_TIME), FontStyle.Bold);
                            }
                            else
                            {
                                item.MEDICINES_MERGE___DATA += "";
                                item.MEDICINES_MERGE_HTU___DATA += "";
                            }

                            item.MEDICINES_MERGE___DATA += String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0} {1}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{2}</td></tr></table>", s1, medi.CONCENTRA, s2);
                            dataRepx += String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0} {1}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{2}</td></tr></table>", s1, medi.CONCENTRA, s2);
                            item.MEDICINES_MERGE_HTU___DATA += String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0} {1}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{2}</td></tr></table>", s1, medi.CONCENTRA, s2);

                            if ((medi.REMEDY_COUNT ?? 0) <= 0)
                            {
                                dataRepx += medi.TUTORIAL;
                                item.MEDICINES_MERGE___DATA += medi.TUTORIAL;
                                item.MEDICINES_MERGE_HTU___DATA += medi.TUTORIAL;
                                if (!string.IsNullOrEmpty(medi.HTU_TEXT))
                                {
                                    item.MEDICINES_MERGE_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    item.MEDICINES_MERGE_HTU___DATA += medi.HTU_TEXT;
                                }
                                if (dem < medicines.Count - 1)
                                {
                                    dataRepx += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    item.MEDICINES_MERGE___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    item.MEDICINES_MERGE_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                }
                            }
                            #region Viec 26771 - tach thuoc cap ve / thuoc dieu tri (format giong MEDICINES_MERGE_HTU___DATA)
                            string rowMergeHtu26771 = String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0} {1}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{2}</td></tr></table>", s1, medi.CONCENTRA, s2);
                            if (medi.IS_HOME_PRES == 1)
                            {
                                if (string.IsNullOrEmpty(item.MEDICINES_MERGE_HTU_HOME_PRES___DATA))
                                {
                                    item.MEDICINES_MERGE_HTU_HOME_PRES___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Thuốc cấp về (BN mang về):", FontStyle.Bold);
                                    item.MEDICINES_MERGE_HTU_HOME_PRES___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                }
                                //Khong in dong "Ngay su dung" cho thuoc cap ve (vien yeu cau bo - thuoc dung sau khi ra vien)
                                item.MEDICINES_MERGE_HTU_HOME_PRES___DATA += rowMergeHtu26771;
                                if ((medi.REMEDY_COUNT ?? 0) <= 0)
                                {
                                    item.MEDICINES_MERGE_HTU_HOME_PRES___DATA += medi.TUTORIAL;
                                    if (!string.IsNullOrEmpty(medi.HTU_TEXT))
                                    {
                                        item.MEDICINES_MERGE_HTU_HOME_PRES___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                        item.MEDICINES_MERGE_HTU_HOME_PRES___DATA += medi.HTU_TEXT;
                                    }
                                    if (demMergeHomePres26771 < countMergeHomePres26771 - 1)
                                    {
                                        item.MEDICINES_MERGE_HTU_HOME_PRES___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    }
                                }
                                demMergeHomePres26771++;
                            }
                            else
                            {
                                if (intructionTimeMergeTreatment26771 != medi.INTRUCTION_TIME)
                                {
                                    intructionTimeMergeTreatment26771 = medi.INTRUCTION_TIME;
                                    item.MEDICINES_MERGE_HTU_TREATMENT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Ngày sử dụng: " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(medi.INTRUCTION_TIME), FontStyle.Bold);
                                }
                                item.MEDICINES_MERGE_HTU_TREATMENT___DATA += rowMergeHtu26771;
                                if ((medi.REMEDY_COUNT ?? 0) <= 0)
                                {
                                    item.MEDICINES_MERGE_HTU_TREATMENT___DATA += medi.TUTORIAL;
                                    if (!string.IsNullOrEmpty(medi.HTU_TEXT))
                                    {
                                        item.MEDICINES_MERGE_HTU_TREATMENT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                        item.MEDICINES_MERGE_HTU_TREATMENT___DATA += medi.HTU_TEXT;
                                    }
                                    if (demMergeTreatment26771 < countMergeTreatment26771 - 1 || countMergeHomePres26771 > 0)
                                    {
                                        item.MEDICINES_MERGE_HTU_TREATMENT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    }
                                }
                                demMergeTreatment26771++;
                            }
                            #endregion

                            MMDataSort.Add(new ExpMestMetyReqADO() { INTRUCTION_DATE = medi.INTRUCTION_DATE, MEDICINE_GROUP_NUM_ORDER = medi.MEDICINE_GROUP_NUM_ORDER, NUM_ORDER_BY_USE_FORM = medi.NUM_ORDER_BY_USE_FORM, TDL_SERVICE_REQ_ID = medi.TDL_SERVICE_REQ_ID, NUM_ORDER = medi.NUM_ORDER, NUMBER_H_N = medi.NUMBER_H_N, USING_COUNT_NUMBER = medi.USING_COUNT_NUMBER, TDL_MEDICINE_TYPE_ID = medi.TDL_MEDICINE_TYPE_ID, DATA_REPX = dataRepx, HTU_TEXT = medi.HTU_TEXT });
                            dem++;
                        }
                        var MMDataSortDes = new List<ExpMestMetyReqADO>();
                        DataMedicine_Merge(MMDataSort, MMDataSortDes);
                        var groupIntructionDate = MMDataSortDes.GroupBy(o => Inventec.Common.DateTime.Convert.TimeNumberToDateString(o.INTRUCTION_DATE)).ToList();
                        foreach (var gut in groupIntructionDate)
                        {
                            if (gut.Key != null)
                            {
                                item.MEDICINES_MERGE_DATE___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Ngày sử dụng: " + gut.Key, FontStyle.Bold);
                                item.MEDICINES_MERGE_DATE_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Ngày sử dụng: " + gut.Key, FontStyle.Bold);
                            }
                            else
                            {
                                item.MEDICINES_MERGE_DATE___DATA += "";
                                item.MEDICINES_MERGE_DATE_HTU___DATA += "";
                            }
                            item.MEDICINES_MERGE_DATE___DATA += string.Join("", gut.ToList().Select(o => o.DATA_REPX));
                            item.MEDICINES_MERGE_DATE_HTU___DATA += string.Join("", gut.ToList().Select(o => o.DATA_REPX + (string.IsNullOrEmpty(o.HTU_TEXT) ? "" : (o.HTU_TEXT + Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br)))));
                        }
                    }

                    //Danh sách để tổng hợp chi tiết của MEDICINES___DATA, MEDICINES_DuTru___DATA,  MEDICINES_THDT___DATA, sắp xếp theo key HIS.Desktop.Plugins.TrackingPrint.OderOption
                    List<ExpMestMetyReqADO> lstExpMestMety = new List<ExpMestMetyReqADO>();

                    //Danh sách gồm dịch vụ của các key [SERVICE_CLS_X01___DATA], [SERVICE_CLS_DuTru_X01___DATA], [SERVICE_CLS_THDT_X01___DATA], [TT_SERVICE___DATA], [TT_SERVICE_DuTru___DATA], [TT_SERVICE_THDT___DATA]
                    List<ServiceCLS> lstServiceCls = new List<ServiceCLS>();
                    if (medicines != null && medicines.Count > 0)
                    {
                        item.MEDICINES___DATA = "";
                        item.MEDICINES___DATA1 = "";
                        item.MEDICINES___DATA2 = "";
                        item.MEDICINES___DATA3 = "";
                        item.MEDICINES_ACIN___DATA = "";
                        item.MEDICINES_TAY___DATA = "";
                        item.MEDICINES_NO_CONCENTRA__DATA = "";
                        item.MEDICINES_HTU___DATA = "";
                        //Viec 26771: tach thuoc dieu tri / thuoc cap ve (mang don ve) cho mau repx
                        item.MEDICINES_TREATMENT___DATA3 = "";
                        item.MEDICINES_HOME_PRES___DATA3 = "";
                        long intructionDateTreatment26771 = 0;
                        int demTreatment26771 = 0;
                        int demHomePres26771 = 0;
                        int countTreatment26771 = medicines.Count(o => o.IS_HOME_PRES != 1);
                        int countHomePres26771 = medicines.Count(o => o.IS_HOME_PRES == 1);
                        int dem = 0;


                        foreach (var medi in medicines)
                        {
                            string s1 = "", sTay = "", ActiveIngrBhytName = "", S1_NoConcentra = "";

                            if (!String.IsNullOrEmpty(medi.MEDICINE_TYPE_CODE) && rdo._WorkPlaceSDO.UsedDayCountingOutStockOption == 1)
                            {
                                medi.NUMBER_H_N = medi.NUMBER_BY_GROUP;
                                medi.NUMBER_BY_TYPE = medi.NUMBER_BY_TYPE_IN_OUT;
                            }

                            s1 += GetUsedDayCounting(medi);
                            if ((medi.REMEDY_COUNT ?? 0) == 0)
                            {
                                s1 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(" " + medi.MEDICINE_TYPE_NAME, FontStyle.Bold);
                                sTay = s1;
                            }
                            else
                            {
                                s1 += " " + medi.MEDICINE_TYPE_NAME;
                            }

                            S1_NoConcentra = s1;
                            s1 += " ";

                            if (medi.MEDICINE_LINE_ID != IMSys.DbConfig.HIS_RS.HIS_MEDICINE_LINE.ID__CP_YHCT)
                            {
                                s1 += medi.CONCENTRA;
                                if ((medi.REMEDY_COUNT ?? 0) == 0)
                                {
                                    sTay += " " + medi.CONCENTRA;
                                }
                            }

                            if (medi.MEDICINE_GROUP_ID == IMSys.DbConfig.HIS_RS.HIS_MEDICINE_GROUP.ID__KS && medi.NUMBER_BY_TYPE == 1 && !String.IsNullOrEmpty(medi.ACTIVE_INGR_BHYT_NAME))
                            {
                                ActiveIngrBhytName += String.Format("&lt;{0}&gt;", medi.ACTIVE_INGR_BHYT_NAME);
                            }
                            string s1Acin = "";
                            s1Acin += GetUsedDayCounting(medi);

                            string nameAcin = medi.MEDICINE_TYPE_NAME;
                            if (!string.IsNullOrEmpty(medi.ACTIVE_INGR_BHYT_NAME))
                            {
                                nameAcin += " (" + medi.ACTIVE_INGR_BHYT_NAME + ")";
                            }

                            if ((medi.REMEDY_COUNT ?? 0) == 0)
                                s1Acin += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(" " + nameAcin, FontStyle.Bold);
                            else
                                s1Acin += " " + nameAcin;

                            s1Acin += " ";
                            if (medi.MEDICINE_LINE_ID != IMSys.DbConfig.HIS_RS.HIS_MEDICINE_LINE.ID__CP_YHCT)
                            {
                                s1Acin += medi.CONCENTRA;
                            }

                            decimal? amount = 0;
                            string strAmount = "";
                            if ((medi.REMEDY_COUNT ?? 0) > 0)
                            {
                                amount = medi.Amount_By_Remedy_Count;
                            }
                            else if (medi.AMOUNT > 0)
                            {
                                amount = medi.AMOUNT;
                            }

                            if (medi.MEDICINE_GROUP_ID == IMSys.DbConfig.HIS_RS.HIS_MEDICINE_GROUP.ID__GN || medi.MEDICINE_GROUP_ID == IMSys.DbConfig.HIS_RS.HIS_MEDICINE_GROUP.ID__HT)//GayNghien..2.4 //HuongThan..2.5
                            {
                                strAmount = ((amount >= 1 && amount < 10) ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) : Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) + "") + " (" + Inventec.Common.String.Convert.CurrencyToVneseString(Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0)) + ")";
                            }
                            else //if (medi.TYPE_ID == 5)
                            {
                                strAmount = ((amount >= 1 && amount < 10) ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) : Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) + "");
                            }
                            //else
                            //    strAmount = Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0);

                            string s2 = strAmount + " " + medi.SERVICE_UNIT_NAME;

                            if (medi.INTRUCTION_TIME_STR > 0)
                            {
                                item.MEDICINES___DATA3 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Ngày sử dụng: " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(medi.INTRUCTION_TIME_STR), FontStyle.Bold);
                                item.MEDICINES_ACIN___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Ngày sử dụng: " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(medi.INTRUCTION_TIME_STR), FontStyle.Bold);
                                item.MEDICINES_NO_CONCENTRA__DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Ngày sử dụng: " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(medi.INTRUCTION_TIME_STR), FontStyle.Bold);

                                if ((medi.REMEDY_COUNT ?? 0) == 0)
                                {
                                    item.MEDICINES_TAY___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Ngày sử dụng: " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(medi.INTRUCTION_TIME_STR), FontStyle.Bold);
                                }
                            }
                            else
                            {
                                item.MEDICINES___DATA3 += "";
                                item.MEDICINES_ACIN___DATA += "";
                                item.MEDICINES_TAY___DATA += "";
                                item.MEDICINES_NO_CONCENTRA__DATA += "";
                            }

                            item.MEDICINES___DATA3 += String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0} {1}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{2}</td></tr></table>", s1, ActiveIngrBhytName, s2);
                            item.MEDICINES_ACIN___DATA += String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", s1Acin, s2);
                            item.MEDICINES_NO_CONCENTRA__DATA += String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0} {1}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{2}</td></tr></table>", S1_NoConcentra, ActiveIngrBhytName, s2);

                            if ((medi.REMEDY_COUNT ?? 0) == 0)
                            {
                                item.MEDICINES_TAY___DATA += String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", sTay, s2);
                            }

                            if ((medi.REMEDY_COUNT ?? 0) <= 0)
                            {
                                item.MEDICINES___DATA3 += medi.TUTORIAL;
                                item.MEDICINES_ACIN___DATA += medi.TUTORIAL;
                                item.MEDICINES_TAY___DATA += medi.TUTORIAL;
                                item.MEDICINES_NO_CONCENTRA__DATA += medi.TUTORIAL;

                                if (dem < medicines.Count - 1)
                                {
                                    item.MEDICINES___DATA3 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    item.MEDICINES_ACIN___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    item.MEDICINES_TAY___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    item.MEDICINES_NO_CONCENTRA__DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                }
                            }

                            #region Viec 26771 - tach thuoc dieu tri / thuoc cap ve (format giong MEDICINES___DATA3)
                            string rowMedi26771 = String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0} {1}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{2}</td></tr></table>", s1, ActiveIngrBhytName, s2);
                            if (medi.IS_HOME_PRES == 1)
                            {
                                if (string.IsNullOrEmpty(item.MEDICINES_HOME_PRES___DATA3))
                                {
                                    item.MEDICINES_HOME_PRES___DATA3 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Thuốc cấp về (BN mang về):", FontStyle.Bold);
                                    item.MEDICINES_HOME_PRES___DATA3 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                }
                                //Khong in dong "Ngay su dung" cho thuoc cap ve (vien yeu cau bo - thuoc dung sau khi ra vien)
                                item.MEDICINES_HOME_PRES___DATA3 += rowMedi26771;
                                if ((medi.REMEDY_COUNT ?? 0) <= 0)
                                {
                                    item.MEDICINES_HOME_PRES___DATA3 += medi.TUTORIAL;
                                    if (demHomePres26771 < countHomePres26771 - 1)
                                    {
                                        item.MEDICINES_HOME_PRES___DATA3 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    }
                                }
                                demHomePres26771++;
                            }
                            else
                            {
                                if (medi.INTRUCTION_DATE != intructionDateTreatment26771)
                                {
                                    intructionDateTreatment26771 = medi.INTRUCTION_DATE;
                                    item.MEDICINES_TREATMENT___DATA3 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Ngày sử dụng: " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(medi.INTRUCTION_DATE), FontStyle.Bold);
                                }
                                item.MEDICINES_TREATMENT___DATA3 += rowMedi26771;
                                if ((medi.REMEDY_COUNT ?? 0) <= 0)
                                {
                                    item.MEDICINES_TREATMENT___DATA3 += medi.TUTORIAL;
                                    if (demTreatment26771 < countTreatment26771 - 1 || countHomePres26771 > 0)
                                    {
                                        item.MEDICINES_TREATMENT___DATA3 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    }
                                }
                                demTreatment26771++;
                            }
                            #endregion

                            if (!String.IsNullOrEmpty(medi.MEDICINE_TYPE_CODE) && rdo._WorkPlaceSDO.UsedDayCountingOutStockOption == 1)
                            {
                                medi.NUMBER_H_N = medi.NUMBER_BY_GROUP;
                                medi.NUMBER_BY_TYPE = medi.NUMBER_BY_TYPE_IN_OUT;
                            }

                            if (medi.INTRUCTION_TIME_STR > 0)
                            {
                                item.MEDICINES___DATA1 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Ngày sử dụng: " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(medi.INTRUCTION_TIME_STR), FontStyle.Bold);
                            }
                            else
                            {
                                item.MEDICINES___DATA1 += "";
                            }

                            string s3 = "", ActiveIngrBhytName3 = "";

                            s3 += GetUsedDayCounting(medi);
                            string strAmount1 = ((medi.AMOUNT >= 1 && medi.AMOUNT < 10) ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(medi.AMOUNT) : Inventec.Common.Number.Convert.NumberToStringRoundMax4(medi.AMOUNT) + "");

                            if (medi.MEDICINE_GROUP_ID == IMSys.DbConfig.HIS_RS.HIS_MEDICINE_GROUP.ID__KS && medi.NUMBER_BY_TYPE == 1 && !String.IsNullOrEmpty(medi.ACTIVE_INGR_BHYT_NAME))
                            {
                                ActiveIngrBhytName3 += " &lt;" + medi.ACTIVE_INGR_BHYT_NAME + "&gt;";
                            }

                            //item.MEDICINES___DATA1 += String.Format("{0}{1} {2} {3}", s1, item1.MEDICINE_TYPE_NAME, item1.CONCENTRA, ((item1.REMEDY_COUNT ?? 0) > 0 ? item1.Amount_By_Remedy_Count + " " + item1.SERVICE_UNIT_NAME : (item1.AMOUNT > 0 ? "   x" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(item1.AMOUNT) + " " + item1.SERVICE_UNIT_NAME + "   " + item1.MEDICINE_USE_FORM_NAME : "")));

                            item.MEDICINES___DATA1 += String.Format("{0}{1}{2} {3} {4}", s3, medi.MEDICINE_TYPE_NAME, medi.CONCENTRA, ActiveIngrBhytName3, ((medi.REMEDY_COUNT ?? 0) > 0 ? medi.Amount_By_Remedy_Count + " " + medi.SERVICE_UNIT_NAME : (medi.AMOUNT > 0 ? "   x" + strAmount1 + " " + medi.SERVICE_UNIT_NAME + "   " + medi.MEDICINE_USE_FORM_NAME : "")));

                            if (medi.PRESCRIPTION_TYPE_ID != 2)
                            {
                                item.MEDICINES___DATA1 += medi.TUTORIAL;
                            }
                            if (dem < medicines.Count - 1)
                            {
                                item.MEDICINES___DATA1 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                            }

                            if (medi.INTRUCTION_TIME_STR > 0)
                            {
                                item.MEDICINES___DATA2 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Ngày sử dụng: " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(medi.INTRUCTION_TIME_STR), FontStyle.Bold);
                            }
                            else
                            {
                                item.MEDICINES___DATA2 += "";
                            }

                            item.MEDICINES___DATA2 += String.Format("{0}--{1}{2} {3}", s3, medi.MEDICINE_TYPE_NAME, ActiveIngrBhytName3, ((medi.REMEDY_COUNT ?? 0) > 0 ? medi.Amount_By_Remedy_Count + " (" + medi.REMEDY_COUNT + " thang) " + medi.SERVICE_UNIT_NAME : (medi.AMOUNT > 0 ? " x" + strAmount1 + " " + medi.SERVICE_UNIT_NAME + "   " + medi.MEDICINE_USE_FORM_NAME : "")));

                            item.MEDICINES___DATA2 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                            item.MEDICINES___DATA2 += "    " + medi.TUTORIAL;
                            if (dem < medicines.Count - 1)
                            {
                                item.MEDICINES___DATA2 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                            }

                            if ((medi.REMEDY_COUNT ?? 0) == 0)
                            {
                                s3 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(" " + medi.MEDICINE_TYPE_NAME, FontStyle.Bold);
                            }
                            else
                            {
                                s3 += " " + medi.MEDICINE_TYPE_NAME;
                            }
                            s3 += " ";

                            if (medi.MEDICINE_LINE_ID != IMSys.DbConfig.HIS_RS.HIS_MEDICINE_LINE.ID__CP_YHCT)
                            {
                                s3 += medi.CONCENTRA;
                            }

                            if (medi.MEDICINE_GROUP_ID == IMSys.DbConfig.HIS_RS.HIS_MEDICINE_GROUP.ID__KS && medi.NUMBER_BY_TYPE == 1 && !String.IsNullOrEmpty(medi.ACTIVE_INGR_BHYT_NAME))
                            {
                                s3 += " &lt;" + medi.ACTIVE_INGR_BHYT_NAME + "&gt;";
                            }
                            if (medi.INTRUCTION_TIME_STR > 0)
                            {
                                item.MEDICINES___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Ngày sử dụng: " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(medi.INTRUCTION_TIME_STR), FontStyle.Bold);
                                item.MEDICINES_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Ngày sử dụng: " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(medi.INTRUCTION_TIME_STR), FontStyle.Bold);
                            }
                            else
                            {
                                item.MEDICINES___DATA += "";
                                item.MEDICINES_HTU___DATA += "";
                            }

                            string fmrData = String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", s3, s2);
                            item.MEDICINES___DATA += fmrData;
                            item.MEDICINES_HTU___DATA += fmrData;
                            s3 = string.Concat("- ") + s3;
                            string dataRepx = fmrData;
                            string dataHtuRepx = fmrData;
                            if ((medi.REMEDY_COUNT ?? 0) <= 0)
                            {
                                dataRepx += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(" " + medi.TUTORIAL, FontStyle.Italic);
                                dataRepx += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                dataHtuRepx += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(" " + medi.HTU_TEXT, FontStyle.Italic);
                                dataHtuRepx += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                item.MEDICINES___DATA += medi.TUTORIAL;
                                item.MEDICINES_HTU___DATA += medi.TUTORIAL;
                                if (!string.IsNullOrEmpty(medi.HTU_TEXT))
                                {
                                    item.MEDICINES_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    item.MEDICINES_HTU___DATA += medi.HTU_TEXT;
                                }
                                if (dem < medicines.Count - 1)
                                {
                                    item.MEDICINES___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    item.MEDICINES_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                }
                            }
                            item.MEDICINE_TYPE_ID = medi.TDL_MEDICINE_TYPE_ID;
                            dem++;

                            string dataHtuFullRepx = dataRepx;
                            if ((medi.REMEDY_COUNT ?? 0) <= 0 && !string.IsNullOrEmpty(medi.HTU_TEXT))
                            {
                                dataHtuFullRepx += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(" " + medi.HTU_TEXT, FontStyle.Italic);
                                dataHtuFullRepx += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                            }

                            lstExpMestMety.Add(new ExpMestMetyReqADO() { INTRUCTION_DATE = medi.INTRUCTION_DATE, INTRUCTION_TIME = medi.INTRUCTION_TIME, INTRUCTION_TIME_STR = medi.INTRUCTION_TIME_STR, MEDICINE_GROUP_NUM_ORDER = medi.MEDICINE_GROUP_NUM_ORDER, NUM_ORDER_BY_USE_FORM = medi.MEDICINE_GROUP_NUM_ORDER ?? -1, TDL_SERVICE_REQ_ID = medi.TDL_SERVICE_REQ_ID, NUM_ORDER = medi.NUM_ORDER, NUMBER_H_N = medi.NUMBER_H_N, TDL_MEDICINE_TYPE_ID = medi.TDL_MEDICINE_TYPE_ID, REMEDY_COUNT = medi.REMEDY_COUNT, USE_TIME = medi.USE_TIME, USE_TIME_TO = medi.USE_TIME_TO, ADVISE = medi.ADVISE, HTU_TEXT = medi.HTU_TEXT, ASSIGN_TIME_TO = medi.ASSIGN_TIME_TO, DAY_COUNT = medi.DAY_COUNT, DATA_REPX = dataRepx, DATA_DAY_REPX = dataRepx, DATA_DAY_HTU_REPX = dataHtuRepx, DATA_DAY_HTU_FULL_REPX = dataHtuFullRepx, MEDICINE_TYPE_CODE = medi.MEDICINE_TYPE_CODE });
                        }
                    }

                    //Thuốc Pha truyền
                    var medicineInfusions = _ExpMestMetyReqADOCommonsMix != null && _ExpMestMetyReqADOCommonsMix.Count > 0 ? _ExpMestMetyReqADOCommonsMix.Where(o => o.TRACKING_ID == item.ID).ToList() : null;

                    if (medicineInfusions == null)
                    {
                        medicineInfusions = new List<ExpMestMetyReqADO>();
                    }

                    if (medicineInfusions != null && medicineInfusions.Count > 0)
                    {
                        medicineInfusions = ProcessSortListExpMestMetyReq(medicineInfusions);
                        var medicineInfusionsGroup = medicineInfusions.Where(p => p.TRACKING_ID == item.ID).GroupBy(o => new { o.EXP_MEST_ID, o.MIXED_INFUSION });

                        item.MEDICINES_INFUSION___DATA = "";
                        item.MEDICINES_INFUSION_DATA_WITH_BOLD_NAME = "";

                        foreach (var InfusionsGroup in medicineInfusionsGroup)
                        {
                            string s1 = "", s2 = "";
                            InfusionsGroup.OrderBy(o => o.IS_MIXED_MAIN ?? 99999).ToList();
                            foreach (var MediIns in InfusionsGroup)
                            {
                                string strAmount = "", s3 = "", s4 = "";

                                strAmount = ((MediIns.AMOUNT >= 1 && MediIns.AMOUNT < 10) ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(MediIns.AMOUNT) : Inventec.Common.Number.Convert.NumberToStringRoundMax4(MediIns.AMOUNT) + "");
                                s1 = GetUsedDayCounting(MediIns);
                                s1 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(" " + MediIns.MEDICINE_TYPE_NAME, FontStyle.Bold);
                                s1 += " " + MediIns.CONCENTRA;
                                if (MediIns.IS_MIXED_MAIN != 1)
                                {
                                    var MixedMain = InfusionsGroup.FirstOrDefault(o => o.IS_MIXED_MAIN == 1);
                                    s1 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br) + (MixedMain != null ? " (Thuốc đi kèm thuốc " + MixedMain.MEDICINE_TYPE_NAME + " " + MixedMain.CONCENTRA + ")" : "");
                                }
                                s2 = strAmount + " " + MediIns.SERVICE_UNIT_NAME + "/ngày";

                                item.MEDICINES_INFUSION___DATA += String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", s1, s2);
                                item.MEDICINES_INFUSION_HTU___DATA += String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", s1, s2);
                                item.MEDICINES_INFUSION___DATA += MediIns.TUTORIAL;
                                item.MEDICINES_INFUSION_HTU___DATA += MediIns.TUTORIAL;
                                if (!string.IsNullOrEmpty(MediIns.HTU_TEXT))
                                {
                                    item.MEDICINES_INFUSION_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    item.MEDICINES_INFUSION_HTU___DATA += MediIns.HTU_TEXT;
                                }
                                s3 += GetUsedDayCounting(MediIns);
                                s3 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(" " + MediIns.MEDICINE_TYPE_NAME, FontStyle.Bold);
                                if (MediIns.MEDICINE_LINE_ID != IMSys.DbConfig.HIS_RS.HIS_MEDICINE_LINE.ID__CP_YHCT)
                                {
                                    s3 += " " + MediIns.CONCENTRA;
                                }

                                s4 = strAmount + " " + MediIns.SERVICE_UNIT_NAME;

                                item.MEDICINES_INFUSION_DATA_WITH_BOLD_NAME += String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0}</td><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", s3, s4);

                                item.MEDICINE_TYPE_ID = MediIns.TDL_MEDICINE_TYPE_ID;
                            }

                            var MixedMain1 = InfusionsGroup.FirstOrDefault(o => o.IS_MIXED_MAIN == 1) ?? null;
                            item.MEDICINES_INFUSION_DATA_WITH_BOLD_NAME += MixedMain1 != null ? MixedMain1.TUTORIAL_INFUSION : "";
                        }
                    }

                    #region Thuốc dự trù

                    item.MEDICINES_DuTru___DATA = "";
                    item.MEDI_DUTRU_NO_CONCENTRA = "";
                    item.MEDICINES_INFUSION_DuTru___DATA = "";
                    item.MEDICINES_OutStock_DuTru__DATA = "";
                    item.MEDICINES_MERGE_DUTRU___DATA = "";

                    item.SERVICE_CLS_DuTru___DATA = "";
                    item.TT_SERVICE_DuTru___DATA = "";
                    List<ExpMestMetyReqADO> MMDuTruDataSort = new List<ExpMestMetyReqADO>();
                    foreach (var ReqDT in _ServiceReqDuTrus)
                    {
                        if (ReqDT.TRACKING_ID == item.ID && ReqDT.IS_NOT_SHOW_MATERIAL_TRACKING == 1)
                        {
                            #region thuốc dự trù gộp
                            var medicineDuTru_Merges = _ExpMestMetyReqADOCommonsDuTru_Merge != null && _ExpMestMetyReqADOCommonsDuTru_Merge.Count > 0 ? _ExpMestMetyReqADOCommonsDuTru_Merge.Where(o => o.TRACKING_ID == item.ID && o.TDL_SERVICE_REQ_ID == ReqDT.ID).ToList() : null;

                            if (medicineDuTru_Merges == null)
                            {
                                medicineDuTru_Merges = new List<ExpMestMetyReqADO>();
                            }

                            if (medicineDuTru_Merges != null && medicineDuTru_Merges.Count > 0)
                            {
                                int dem = 0;
                                medicineDuTru_Merges = ProcessSortListExpMestMetyReq(medicineDuTru_Merges);
                                foreach (var medi in medicineDuTru_Merges)
                                {
                                    string s1 = "";

                                    s1 += GetUsedDayCounting(medi);

                                    if ((medi.REMEDY_COUNT ?? 0) == 0)
                                    {
                                        s1 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(" " + medi.MEDICINE_TYPE_NAME, FontStyle.Bold);
                                    }
                                    else
                                    {
                                        s1 += " " + medi.MEDICINE_TYPE_NAME;
                                    }
                                    s1 += " " + medi.CONCENTRA;
                                    if (medi.IS_MIXED_MAIN != 1 && medi.MIXED_INFUSION > 0)
                                    {
                                        var MediMixMain = medicineDuTru_Merges.FirstOrDefault(o => o.EXP_MEST_ID == medi.EXP_MEST_ID && o.MIXED_INFUSION == medi.MIXED_INFUSION && o.IS_MIXED_MAIN == 1);
                                        if (MediMixMain != null)
                                        {
                                            s1 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br) + "(" + MediMixMain.MEDICINE_TYPE_NAME + " " + MediMixMain.CONCENTRA + ")";
                                        }
                                    }


                                    decimal? amount = 0;
                                    string strAmount = "";
                                    if ((medi.REMEDY_COUNT ?? 0) > 0)
                                    {
                                        amount = medi.Amount_By_Remedy_Count;
                                    }
                                    else if (medi.AMOUNT > 0)
                                    {
                                        amount = medi.AMOUNT;
                                    }

                                    if (medi.MEDICINE_GROUP_ID == IMSys.DbConfig.HIS_RS.HIS_MEDICINE_GROUP.ID__GN || medi.MEDICINE_GROUP_ID == IMSys.DbConfig.HIS_RS.HIS_MEDICINE_GROUP.ID__HT)//GayNghien..2.4 //HuongThan..2.5
                                    {
                                        strAmount = ((amount >= 1 && amount < 10) ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) : Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) + "") + " (" + Inventec.Common.String.Convert.CurrencyToVneseString(Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0)) + ")";
                                    }
                                    else
                                    {
                                        strAmount = ((amount >= 1 && amount < 10) ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) : Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) + "");
                                    }

                                    string s2 = strAmount + " " + medi.SERVICE_UNIT_NAME;
                                    if (dem == 0 && ReqDT.USE_TIME != null)
                                    {
                                        item.MEDICINES_MERGE_DUTRU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Đơn thuốc dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(ReqDT.USE_TIME ?? 0), FontStyle.Bold);
                                        item.MEDICINES_MERGE_DUTRU_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Đơn thuốc dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(ReqDT.USE_TIME ?? 0), FontStyle.Bold);
                                    }
                                    else
                                    {
                                        item.MEDICINES_MERGE_DUTRU___DATA += "";
                                        item.MEDICINES_MERGE_DUTRU_HTU___DATA += "";
                                    }
                                    string dataRepx = String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", s1, s2);
                                    item.MEDICINES_MERGE_DUTRU___DATA += String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", s1, s2);

                                    item.MEDICINES_MERGE_DUTRU_HTU___DATA += String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", s1, s2);

                                    if ((medi.REMEDY_COUNT ?? 0) <= 0)
                                    {
                                        dataRepx += medi.TUTORIAL;
                                        dataRepx += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                        item.MEDICINES_MERGE_DUTRU___DATA += medi.TUTORIAL;
                                        item.MEDICINES_MERGE_DUTRU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);

                                        item.MEDICINES_MERGE_DUTRU_HTU___DATA += medi.TUTORIAL;
                                        if (!string.IsNullOrEmpty(medi.HTU_TEXT))
                                        {
                                            item.MEDICINES_MERGE_DUTRU_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                            item.MEDICINES_MERGE_DUTRU_HTU___DATA += medi.HTU_TEXT;
                                        }
                                    }

                                    item.MEDICINE_TYPE_ID = medi.TDL_MEDICINE_TYPE_ID;
                                    MMDuTruDataSort.Add(new ExpMestMetyReqADO() { USE_TIME = ReqDT.USE_TIME, MEDICINE_GROUP_NUM_ORDER = medi.MEDICINE_GROUP_NUM_ORDER, NUM_ORDER_BY_USE_FORM = medi.NUM_ORDER_BY_USE_FORM, TDL_SERVICE_REQ_ID = medi.TDL_SERVICE_REQ_ID, NUM_ORDER = medi.NUM_ORDER, NUMBER_H_N = medi.NUMBER_H_N, USING_COUNT_NUMBER = medi.USING_COUNT_NUMBER, TDL_MEDICINE_TYPE_ID = medi.TDL_MEDICINE_TYPE_ID, DATA_REPX = dataRepx, HTU_TEXT = medi.HTU_TEXT, IS_HOME_PRES = ((ReqDT.IS_HOME_PRES == 1 || medi.IS_HOME_PRES == 1) ? 1 : 0) });
                                    dem++;
                                }
                            }
                            #endregion

                            #region thuốc trong kho dự trù
                            var medicineDuTrus = _ExpMestMetyReqADOCommonsDuTru != null && _ExpMestMetyReqADOCommonsDuTru.Count > 0 ? _ExpMestMetyReqADOCommonsDuTru.Where(o => o.TRACKING_ID == item.ID && o.TDL_SERVICE_REQ_ID == ReqDT.ID).ToList() : null;

                            if (medicineDuTrus == null)
                            {
                                medicineDuTrus = new List<ExpMestMetyReqADO>();
                            }

                            if (medicineDuTrus != null && medicineDuTrus.Count > 0)
                            {
                                int dem = 0;

                                medicineDuTrus = ProcessSortListExpMestMetyReq(medicineDuTrus);
                                foreach (var medi in medicineDuTrus)
                                {
                                    string s1 = "", S1_NoConcentra = "";

                                    s1 += GetUsedDayCounting(medi);

                                    if ((medi.REMEDY_COUNT ?? 0) == 0)
                                    {
                                        s1 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(" " + medi.MEDICINE_TYPE_NAME, FontStyle.Bold);
                                    }
                                    else
                                    {
                                        s1 += " " + medi.MEDICINE_TYPE_NAME;
                                    }
                                    S1_NoConcentra = s1;
                                    s1 += " ";

                                    if (medi.MEDICINE_LINE_ID != IMSys.DbConfig.HIS_RS.HIS_MEDICINE_LINE.ID__CP_YHCT)
                                    {
                                        s1 += medi.CONCENTRA;
                                    }

                                    decimal? amount = 0;
                                    string strAmount = "";
                                    if ((medi.REMEDY_COUNT ?? 0) > 0)
                                    {
                                        amount = medi.Amount_By_Remedy_Count;
                                    }
                                    else if (medi.AMOUNT > 0)
                                    {
                                        amount = medi.AMOUNT;
                                    }

                                    if (medi.MEDICINE_GROUP_ID == IMSys.DbConfig.HIS_RS.HIS_MEDICINE_GROUP.ID__GN || medi.MEDICINE_GROUP_ID == IMSys.DbConfig.HIS_RS.HIS_MEDICINE_GROUP.ID__HT)//GayNghien..2.4 //HuongThan..2.5
                                    {
                                        strAmount = ((amount >= 1 && amount < 10) ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) : Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) + "") + " (" + Inventec.Common.String.Convert.CurrencyToVneseString(Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0)) + ")";
                                    }
                                    else
                                    {
                                        strAmount = ((amount >= 1 && amount < 10) ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) : Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) + "");
                                    }

                                    string s2 = strAmount + " " + medi.SERVICE_UNIT_NAME;

                                    if (dem == 0 && ReqDT.USE_TIME != null)
                                    {
                                        item.MEDICINES_DuTru___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Đơn thuốc dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(ReqDT.USE_TIME ?? 0), FontStyle.Bold);
                                        item.MEDI_DUTRU_NO_CONCENTRA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Đơn thuốc dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(ReqDT.USE_TIME ?? 0), FontStyle.Bold);
                                        item.MEDICINES_DuTru_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Đơn thuốc dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(ReqDT.USE_TIME ?? 0), FontStyle.Bold);
                                    }
                                    else
                                    {
                                        item.MEDICINES_DuTru___DATA += "";
                                        item.MEDI_DUTRU_NO_CONCENTRA += "";
                                        item.MEDICINES_DuTru_HTU___DATA += "";
                                    }
                                    string frmData = String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", s1, s2);
                                    item.MEDICINES_DuTru___DATA += frmData;
                                    item.MEDICINES_DuTru_HTU___DATA += frmData;
                                    s1 = string.Concat("- ") + s1;
                                    string dataRepx = frmData;
                                    string dataHtuRepx = frmData;
                                    item.MEDI_DUTRU_NO_CONCENTRA += String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", S1_NoConcentra, s2);
                                    if ((medi.REMEDY_COUNT ?? 0) <= 0)
                                    {
                                        dataRepx += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(" " + medi.TUTORIAL, FontStyle.Italic);
                                        dataRepx += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                        dataHtuRepx += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(" " + medi.HTU_TEXT, FontStyle.Italic);
                                        dataHtuRepx += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                        item.MEDICINES_DuTru___DATA += medi.TUTORIAL;
                                        item.MEDICINES_DuTru_HTU___DATA += medi.TUTORIAL;
                                        item.MEDI_DUTRU_NO_CONCENTRA += medi.TUTORIAL;
                                        //if (dem < medicineDuTrus.Count - 1)
                                        //{
                                        item.MEDICINES_DuTru___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                        item.MEDI_DUTRU_NO_CONCENTRA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                        item.MEDICINES_DuTru_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                        //}
                                        if (!string.IsNullOrEmpty(medi.HTU_TEXT))
                                        {
                                            item.MEDICINES_DuTru_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                            item.MEDICINES_DuTru_HTU___DATA += medi.HTU_TEXT;
                                        }
                                    }

                                    item.MEDICINE_TYPE_ID = medi.TDL_MEDICINE_TYPE_ID;
                                    dem++;
                                    string dataHtuFullRepx = dataRepx;
                                    if ((medi.REMEDY_COUNT ?? 0) <= 0 && !string.IsNullOrEmpty(medi.HTU_TEXT))
                                    {
                                        dataHtuFullRepx += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(" " + medi.HTU_TEXT, FontStyle.Italic);
                                        dataHtuFullRepx += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    }

                                    lstExpMestMety.Add(new ExpMestMetyReqADO() { INTRUCTION_DATE = medi.INTRUCTION_DATE, INTRUCTION_TIME = medi.INTRUCTION_TIME, INTRUCTION_TIME_STR = medi.INTRUCTION_TIME_STR, MEDICINE_GROUP_NUM_ORDER = medi.MEDICINE_GROUP_NUM_ORDER, NUM_ORDER_BY_USE_FORM = medi.MEDICINE_GROUP_NUM_ORDER ?? -1, TDL_SERVICE_REQ_ID = medi.TDL_SERVICE_REQ_ID, NUM_ORDER = medi.NUM_ORDER, NUMBER_H_N = medi.NUMBER_H_N, TDL_MEDICINE_TYPE_ID = medi.TDL_MEDICINE_TYPE_ID, REMEDY_COUNT = medi.REMEDY_COUNT, ASSIGN_TIME_TO = medi.ASSIGN_TIME_TO, USE_TIME = ReqDT.USE_TIME, USE_TIME_TO = medi.USE_TIME_TO, ADVISE = medi.ADVISE, HTU_TEXT = medi.HTU_TEXT, DAY_COUNT = medi.DAY_COUNT, DATA_REPX = dataRepx, DATA_DAY_REPX = dataRepx, DATA_DAY_HTU_REPX = dataHtuRepx, DATA_DAY_HTU_FULL_REPX = dataHtuFullRepx, MEDICINE_TYPE_CODE = medi.MEDICINE_TYPE_CODE });
                                }
                            }
                            #endregion

                            #region Thuốc Pha truyền dự trù
                            var medicineInfusion_DuTrus = _MediInfusionDutru != null && _MediInfusionDutru.Count > 0 ? _MediInfusionDutru.Where(o => o.TRACKING_ID == item.ID && o.TDL_SERVICE_REQ_ID == ReqDT.ID).ToList() : null;

                            if (medicineInfusion_DuTrus == null)
                            {
                                medicineInfusion_DuTrus = new List<ExpMestMetyReqADO>();
                            }

                            if (medicineInfusion_DuTrus != null && medicineInfusion_DuTrus.Count > 0)
                            {
                                var medicineInfusion_DuTruGroup = medicineInfusion_DuTrus.GroupBy(o => new { o.EXP_MEST_ID, o.MIXED_INFUSION });

                                int checkdem = 0;
                                foreach (var InfusionsGroup in medicineInfusion_DuTruGroup)
                                {
                                    string s1 = "", s2 = "";
                                    InfusionsGroup.OrderBy(o => o.IS_MIXED_MAIN ?? 99999).ToList();

                                    var InfusionsList = ProcessSortListExpMestMetyReq(InfusionsGroup.ToList());
                                    foreach (var MediIns in InfusionsList)
                                    {
                                        if (checkdem == 0 && ReqDT.USE_TIME != null)
                                        {
                                            item.MEDICINES_INFUSION_DuTru___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Đơn thuốc pha truyền dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(ReqDT.USE_TIME ?? 0), FontStyle.Bold);
                                            item.MEDICINES_INFUSION_DuTru_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Đơn thuốc pha truyền dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(ReqDT.USE_TIME ?? 0), FontStyle.Bold);
                                        }

                                        string strAmount = "";

                                        strAmount = ((MediIns.AMOUNT >= 1 && MediIns.AMOUNT < 10) ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(MediIns.AMOUNT) : Inventec.Common.Number.Convert.NumberToStringRoundMax4(MediIns.AMOUNT) + "");
                                        s1 = GetUsedDayCounting(MediIns);
                                        s1 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(" " + MediIns.MEDICINE_TYPE_NAME, FontStyle.Bold);
                                        s1 += " " + MediIns.CONCENTRA;
                                        if (MediIns.IS_MIXED_MAIN != 1)
                                        {
                                            var MixedMain = InfusionsGroup.FirstOrDefault(o => o.IS_MIXED_MAIN == 1);
                                            s1 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br) + (MixedMain != null ? " (Thuốc đi kèm thuốc " + MixedMain.MEDICINE_TYPE_NAME + " " + MixedMain.CONCENTRA + ")" : "");
                                        }
                                        s2 = strAmount + " " + MediIns.SERVICE_UNIT_NAME + "/ngày";

                                        item.MEDICINES_INFUSION_DuTru___DATA += String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", s1, s2);

                                        item.MEDICINES_INFUSION_DuTru___DATA += MediIns.TUTORIAL;

                                        item.MEDICINES_INFUSION_DuTru_HTU___DATA += String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", s1, s2);

                                        item.MEDICINES_INFUSION_DuTru_HTU___DATA += MediIns.TUTORIAL;
                                        if (!string.IsNullOrEmpty(MediIns.HTU_TEXT))
                                        {
                                            item.MEDICINES_INFUSION_DuTru_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                            item.MEDICINES_INFUSION_DuTru_HTU___DATA += MediIns.HTU_TEXT;
                                        }
                                        item.MEDICINE_TYPE_ID = MediIns.TDL_MEDICINE_TYPE_ID;
                                        checkdem++;
                                    }
                                    item.MEDICINES_INFUSION_DuTru___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    item.MEDICINES_INFUSION_DuTru_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                }
                            }
                            #endregion

                            #region thuốc mua ngoài dụ trù
                            var OutStockDuTrus = _ServiceReqMetyADOs != null && _ServiceReqMetyADOs.Count > 0 ? _ServiceReqMetyADOs.Where(o => o.TRACKING_ID == item.ID && o.SERVICE_REQ_ID == ReqDT.ID).ToList() : null;

                            if (OutStockDuTrus == null)
                            {
                                OutStockDuTrus = new List<ServiceReqMetyADO>();
                            }

                            if (OutStockDuTrus != null && OutStockDuTrus.Count > 0)
                            {
                                int dem = 0;

                                OutStockDuTrus = ProcessSortListServiceReqMety(OutStockDuTrus);
                                foreach (var medi in OutStockDuTrus)
                                {
                                    string s1 = "";

                                    s1 += medi.MEDICINE_TYPE_NAME + " ";
                                    decimal? amount = 0;
                                    string strAmount = "";
                                    if (medi.AMOUNT > 0)
                                    {
                                        amount = medi.AMOUNT;
                                    }

                                    strAmount = ((amount >= 1 && amount < 10) ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) : Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) + "");

                                    string s2 = strAmount + " " + medi.SERVICE_UNIT_NAME;

                                    if (dem == 0 && ReqDT.USE_TIME != null)
                                    {
                                        item.MEDICINES_OutStock_DuTru__DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Đơn thuốc dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(ReqDT.USE_TIME ?? 0), FontStyle.Bold);
                                        item.MEDICINES_OutStock_DuTru_HTU__DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Đơn thuốc dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(ReqDT.USE_TIME ?? 0), FontStyle.Bold);
                                    }
                                    else
                                    {
                                        item.MEDICINES_OutStock_DuTru__DATA += "";
                                        item.MEDICINES_OutStock_DuTru_HTU__DATA += "";
                                    }
                                    string dataRepx = String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", s1, s2);
                                    dataRepx += medi.TUTORIAL;
                                    dataRepx += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    item.MEDICINES_OutStock_DuTru__DATA += dataRepx;


                                    item.MEDICINES_OutStock_DuTru_HTU__DATA += String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", s1, s2);
                                    item.MEDICINES_OutStock_DuTru_HTU__DATA += medi.TUTORIAL;
                                    item.MEDICINES_OutStock_DuTru_HTU__DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    if (!string.IsNullOrEmpty(medi.HTU_TEXT))
                                    {
                                        item.MEDICINES_OutStock_DuTru_HTU__DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                        item.MEDICINES_OutStock_DuTru_HTU__DATA += medi.HTU_TEXT;
                                    }
                                    item.MEDICINE_TYPE_ID = medi.MEDICINE_TYPE_ID;

                                    MMDuTruDataSort.Add(new ExpMestMetyReqADO() { USE_TIME = ReqDT.USE_TIME, MEDICINE_GROUP_NUM_ORDER = medi.NUM_ORDER_MEDICINE_GROUP, NUM_ORDER_BY_USE_FORM = medi.NUM_ORDER_MEDICINE_USE_FORM ?? 0, TDL_SERVICE_REQ_ID = medi.SERVICE_REQ_ID, NUM_ORDER = medi.NUM_ORDER, NUMBER_H_N = medi.NUMBER_BY_GROUP, USING_COUNT_NUMBER = null, TDL_MEDICINE_TYPE_ID = medi.MEDICINE_TYPE_ID, DATA_REPX = dataRepx, IS_HOME_PRES = (ReqDT.IS_HOME_PRES == 1 ? 1 : 0) });
                                    dem++;
                                }
                            }
                            #endregion
                        }

                    }
                    #region MEDICINES_MERGE_DATE_DUTRU___DATA 
                    MMDuTruDataSort = DataMedicineGroupByUseTime_Merge(MMDuTruDataSort);
                    var groupUseTime = MMDuTruDataSort.GroupBy(o => Inventec.Common.DateTime.Convert.TimeNumberToDateString(o.USE_TIME ?? 0)).ToList();
                    item.MEDICINES_MERGE_DATE_DUTRU___DATA = "";
                    item.MEDICINES_MERGE_DATE_DUTRU_HTU___DATA = "";
                    foreach (var gut in groupUseTime)
                    {
                        if (gut.Key != null)
                        {
                            item.MEDICINES_MERGE_DATE_DUTRU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Đơn thuốc dự trù ngày " + gut.Key, FontStyle.Bold);
                            item.MEDICINES_MERGE_DATE_DUTRU_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Đơn thuốc dự trù ngày " + gut.Key, FontStyle.Bold);
                        }
                        else
                        {
                            item.MEDICINES_MERGE_DATE_DUTRU___DATA += "";
                            item.MEDICINES_MERGE_DATE_DUTRU_HTU___DATA += "";
                        }
                        item.MEDICINES_MERGE_DATE_DUTRU___DATA += string.Join("", DataMedicineGroupByUseTime_Merge(gut.ToList()).Select(o => o.DATA_REPX));
                        item.MEDICINES_MERGE_DATE_DUTRU_HTU___DATA += string.Join("", DataMedicineGroupByUseTime_Merge(gut.ToList()).Select(o => o.DATA_REPX + (string.IsNullOrEmpty(o.HTU_TEXT) ? "" : (o.HTU_TEXT + Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br)))));

                    }

                    #region Viec 26771 - tach don du tru cap ve / dieu tri (format giong MEDICINES_MERGE_DATE_DUTRU_HTU___DATA)
                    item.MEDICINES_MERGE_DATE_DUTRU_HTU_TREATMENT___DATA = "";
                    item.MEDICINES_MERGE_DATE_DUTRU_HTU_HOME_PRES___DATA = "";
                    foreach (var gut in groupUseTime)
                    {
                        var gutTreatment26771 = gut.Where(o => o.IS_HOME_PRES != 1).ToList();
                        var gutHomePres26771 = gut.Where(o => o.IS_HOME_PRES == 1).ToList();
                        if (gutTreatment26771.Count > 0)
                        {
                            if (gut.Key != null)
                            {
                                item.MEDICINES_MERGE_DATE_DUTRU_HTU_TREATMENT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Đơn thuốc dự trù ngày " + gut.Key, FontStyle.Bold);
                            }
                            item.MEDICINES_MERGE_DATE_DUTRU_HTU_TREATMENT___DATA += string.Join("", DataMedicineGroupByUseTime_Merge(gutTreatment26771).Select(o => o.DATA_REPX + (string.IsNullOrEmpty(o.HTU_TEXT) ? "" : (o.HTU_TEXT + Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br)))));
                        }
                        if (gutHomePres26771.Count > 0)
                        {
                            if (gut.Key != null)
                            {
                                item.MEDICINES_MERGE_DATE_DUTRU_HTU_HOME_PRES___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Đơn thuốc dự trù ngày " + gut.Key + " (Thuốc cấp về - BN mang về)", FontStyle.Bold);
                            }
                            item.MEDICINES_MERGE_DATE_DUTRU_HTU_HOME_PRES___DATA += string.Join("", DataMedicineGroupByUseTime_Merge(gutHomePres26771).Select(o => o.DATA_REPX + (string.IsNullOrEmpty(o.HTU_TEXT) ? "" : (o.HTU_TEXT + Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br)))));
                        }
                    }
                    #endregion
                    #endregion
                    #endregion

                    #region dịch vụ dự trù

                    if (_ServiceReqDuTrus != null && _ServiceReqDuTrus.Count > 0)
                    {
                        #region dvu cls dự trù
                        List<ServiceCLS> ServiceAll = new List<ServiceCLS>();
                        if (_ServiceClsDuTru != null && _ServiceClsDuTru.Count > 0 && _ServiceClsDuTru.Exists(o => o.TRACKING_ID == item.ID))
                        {
                            //_ServiceClsDuTru.ForEach(o => o.USE_TIME = _ServiceReqDuTrus.FirstOrDefault(ReqDT => o.SERVICE_REQ_ID == ReqDT.ID).USE_TIME);
                            //ServiceAll.AddRange(ClsDuTrus);
                            var _ServiceClsDuTruGroupUseTime = _ServiceClsDuTru.Where(o => o.TRACKING_ID == item.ID).OrderBy(o => o.USE_TIME).GroupBy(o => ToUseDateKey3352(o.USE_TIME)).ToList();
                            {
                                foreach (var lstService in _ServiceClsDuTruGroupUseTime)
                                {
                                    string title = Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(lstService.Key ?? 0), FontStyle.Bold);
                                    item.SERVICE_CLS_DuTru___DATA += title;
                                    item.SERVICE_CLS_DuTru___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    item.SERVICE_CLS_DuTru_X01___DATA += title;
                                    item.SERVICE_CLS_DuTru_X01___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    var groupByServiceType = lstService.GroupBy(o => o.TDL_SERVICE_TYPE_ID).ToList();

                                    foreach (var serviceType in groupByServiceType)
                                    {
                                        var namesvt = rdo._ServiceTypes.FirstOrDefault(p => p.ID == serviceType.Key);
                                        item.SERVICE_CLS_DuTru___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(namesvt.SERVICE_TYPE_NAME + ": ", FontStyle.Bold);
                                        item.SERVICE_CLS_DuTru_X01___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(namesvt.SERVICE_TYPE_NAME + ": ", FontStyle.Bold);
                                        List<string> serviceClss = new List<string>();
                                        List<string> serviceClss01 = new List<string>();
                                        foreach (var service in serviceType.ToList())
                                        {
                                            string s1 = (service.SERVICE_NAME ?? service.TDL_SERVICE_NAME) + " ";
                                            decimal? amount = 0;
                                            string strAmount = "";
                                            if (service.AMOUNT > 0)
                                            {
                                                amount = service.AMOUNT;
                                            }

                                            strAmount = ((amount >= 1 && amount < 10) ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) : Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) + "");

                                            serviceClss.Add(string.Format("{0}x{1}", s1, amount));
                                            serviceClss01.Add(string.Format("{0}x{1}", s1, strAmount));

                                            lstServiceCls.Add(new ServiceCLS() { SERVICE_TYPE_NAME = namesvt.SERVICE_TYPE_NAME, SERVICE_NAME = s1, AMOUNT = service.AMOUNT, INSTRUCTION_NOTE = service.INSTRUCTION_NOTE, NUM_ORDER_SERVICE_TYPE = namesvt.NUM_ORDER ?? Int64.MinValue, IsGoupService = service.IsGoupService, USE_TIME = service.USE_TIME, TDL_INTRUCTION_TIME = service.TDL_INTRUCTION_TIME, TDL_SERVICE_UNIT_ID = service.TDL_SERVICE_UNIT_ID, SERVICE_ID = service.SERVICE_ID, serviceSplits = service.serviceSplits, TDL_SERVICE_TYPE_ID = service.TDL_SERVICE_TYPE_ID });

                                        }
                                        if (serviceClss != null && serviceClss.Count > 0)
                                        {
                                            item.SERVICE_CLS_DuTru___DATA += string.Join("; ", serviceClss);
                                            item.SERVICE_CLS_DuTru___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);

                                            item.SERVICE_CLS_DuTru_X01___DATA += string.Join("; ", serviceClss01);
                                            item.SERVICE_CLS_DuTru_X01___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                        }
                                    }
                                }
                            }
                        }
                        #endregion

                        #region dvu tt dự trù
                        //var TtDutrus = this._TTServices != null && this._TTServices.Count > 0 ? this._TTServices.Where(o => _ServiceReqDuTrus.Exists(ReqDT => o.SERVICE_REQ_ID == ReqDT.ID && (ReqDT.USE_TIME ?? 0) > ReqDT.INTRUCTION_TIME)).ToList() : new List<ServiceCLS>();
                        if (_ServiceTtDuTru != null && _ServiceTtDuTru.Count > 0 && _ServiceTtDuTru.Exists(o => o.TRACKING_ID == item.ID))
                        {
                            //ServiceAll.AddRange(TtDutrus);
                            var _ServiceTtDuTruGroupUseTime = _ServiceTtDuTru.Where(o => o.TRACKING_ID == item.ID).OrderBy(o => o.USE_TIME).GroupBy(o => ToUseDateKey3352(o.USE_TIME)).ToList();
                            {
                                foreach (var lstService in _ServiceTtDuTruGroupUseTime)
                                {
                                    string title = Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(lstService.Key ?? 0), FontStyle.Bold);
                                    item.TT_SERVICE_DuTru___DATA += title;
                                    item.TT_SERVICE_DuTru___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    var groupByServiceType = lstService.GroupBy(o => o.TDL_SERVICE_TYPE_ID).ToList();

                                    foreach (var serviceType in groupByServiceType)
                                    {
                                        var namesvt = rdo._ServiceTypes.FirstOrDefault(p => p.ID == serviceType.Key);
                                        item.TT_SERVICE_DuTru___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(namesvt.SERVICE_TYPE_NAME + ": ", FontStyle.Bold);
                                        List<string> serviceTts = new List<string>();
                                        foreach (var service in serviceType.ToList())
                                        {
                                            var s1 = (service.SERVICE_NAME ?? service.TDL_SERVICE_NAME) + (!string.IsNullOrEmpty(service.INSTRUCTION_NOTE) ? "    -     " + service.INSTRUCTION_NOTE : "");
                                            serviceTts.Add(string.Format("{0}", s1));

                                            lstServiceCls.Add(new ServiceCLS() { SERVICE_TYPE_NAME = namesvt.SERVICE_TYPE_NAME, SERVICE_NAME = s1, AMOUNT = service.AMOUNT, INSTRUCTION_NOTE = service.INSTRUCTION_NOTE, NUM_ORDER_SERVICE_TYPE = namesvt.NUM_ORDER ?? Int64.MinValue, IsGoupService = service.IsGoupService, USE_TIME = service.USE_TIME, TDL_INTRUCTION_TIME = service.TDL_INTRUCTION_TIME, TDL_SERVICE_UNIT_ID = service.TDL_SERVICE_UNIT_ID, SERVICE_ID = service.SERVICE_ID, serviceSplits = service.serviceSplits, TDL_SERVICE_TYPE_ID = service.TDL_SERVICE_TYPE_ID });

                                        }
                                        if (serviceTts != null && serviceTts.Count > 0)
                                        {
                                            item.TT_SERVICE_DuTru___DATA += string.Join("; ", serviceTts);
                                            item.TT_SERVICE_DuTru___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                        }
                                    }
                                }
                            }
                        }
                        #endregion

                        #region Group Dự trù về theo ngày
                        //if (ServiceAll != null && ServiceAll.Count > 0)
                        //{
                        //    var groupServiceByUseTime = ServiceAll.GroupBy(o => o.USE_TIME).ToList();
                        //    foreach (var svs in groupServiceByUseTime)
                        //    {
                        //        int demService = 0;
                        //        foreach (var service in svs.ToList())
                        //        {
                        //            bool IsCls = ClsDuTrus.Exists(o => o.SERVICE_ID == service.SERVICE_ID);
                        //            string s1 = "";

                        //            s1 += (service.SERVICE_NAME ?? service.TDL_SERVICE_NAME) + " ";
                        //            decimal? amount = 0;
                        //            string strAmount = "";
                        //            if (service.AMOUNT > 0)
                        //            {
                        //                amount = service.AMOUNT;
                        //            }

                        //            strAmount = ((amount >= 1 && amount < 10) ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) : Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) + "");

                        //            string s2 = strAmount;


                        //            if (demService == 0)
                        //            {
                        //                string title = Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(svs.Key ?? 0), FontStyle.Bold);
                        //                if (IsCls)
                        //                    item.SERVICE_CLS_DuTru___DATA += title;
                        //                else
                        //                    item.TT_SERVICE_DuTru___DATA += title;
                        //            }
                        //            var content = String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", s1, s2);
                        //            if (IsCls)
                        //            {
                        //                item.SERVICE_CLS_DuTru___DATA += content;
                        //                item.SERVICE_CLS_DuTru___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                        //            }
                        //            else
                        //            {
                        //                item.TT_SERVICE_DuTru___DATA += content;
                        //                item.TT_SERVICE_DuTru___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                        //            }
                        //            demService++;
                        //        }
                        //    }
                        //}
                        #endregion
                    }
                    #endregion

                    #region Thuốc thực hiện dự trù
                    List<ExpMestMetyReqADO> MMThdt = new List<ExpMestMetyReqADO>();
                    item.MEDICINES_THDT___DATA = "";
                    item.MEDI_THDT_NO_CONCENTRA = "";
                    item.MEDICINES_INFUSION_THDT___DATA = "";
                    item.MEDICINES_OutStock_THDT__DATA = "";

                    item.SERVICE_CLS_THDT___DATA = "";
                    item.TT_SERVICE_THDT___DATA = "";
                    foreach (var ReqTHDT in _ServiceReqTHDT)
                    {
                        if (ReqTHDT.USED_FOR_TRACKING_ID == item.ID && ReqTHDT.IS_NOT_SHOW_MATERIAL_TRACKING == 1)
                        {
                            #region trong kho thực hiện dự trù
                            var medicineTHDTs = _ExpMestMetyReqADOCommonsTHDT != null && _ExpMestMetyReqADOCommonsTHDT.Count > 0 ? _ExpMestMetyReqADOCommonsTHDT.Where(o => o.USED_FOR_TRACKING_ID == item.ID && o.TDL_SERVICE_REQ_ID == ReqTHDT.ID).ToList() : null;

                            if (medicineTHDTs == null)
                            {
                                medicineTHDTs = new List<ExpMestMetyReqADO>();
                            }

                            if (medicineTHDTs != null && medicineTHDTs.Count > 0)
                            {
                                int dem = 0;

                                medicineTHDTs = ProcessSortListExpMestMetyReq(medicineTHDTs);
                                foreach (var medi in medicineTHDTs)
                                {
                                    string s1 = "", S1_NoConcentra = "";

                                    s1 += GetUsedDayCounting(medi);

                                    if ((medi.REMEDY_COUNT ?? 0) == 0)
                                    {
                                        s1 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(" " + medi.MEDICINE_TYPE_NAME, FontStyle.Bold);
                                    }
                                    else
                                    {
                                        s1 += " " + medi.MEDICINE_TYPE_NAME;
                                    }
                                    S1_NoConcentra = s1;
                                    s1 += " ";

                                    if (medi.MEDICINE_LINE_ID != IMSys.DbConfig.HIS_RS.HIS_MEDICINE_LINE.ID__CP_YHCT)
                                    {
                                        s1 += medi.CONCENTRA;
                                    }

                                    decimal? amount = 0;
                                    string strAmount = "";
                                    if ((medi.REMEDY_COUNT ?? 0) > 0)
                                    {
                                        amount = medi.Amount_By_Remedy_Count;
                                    }
                                    else if (medi.AMOUNT > 0)
                                    {
                                        amount = medi.AMOUNT;
                                    }

                                    if (medi.MEDICINE_GROUP_ID == IMSys.DbConfig.HIS_RS.HIS_MEDICINE_GROUP.ID__GN || medi.MEDICINE_GROUP_ID == IMSys.DbConfig.HIS_RS.HIS_MEDICINE_GROUP.ID__HT)//GayNghien..2.4 //HuongThan..2.5
                                    {
                                        strAmount = ((amount >= 1 && amount < 10) ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) : Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) + "") + " (" + Inventec.Common.String.Convert.CurrencyToVneseString(Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0)) + ")";
                                    }
                                    else
                                    {
                                        strAmount = ((amount >= 1 && amount < 10) ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) : Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) + "");
                                    }

                                    string s2 = strAmount + " " + medi.SERVICE_UNIT_NAME;

                                    if (dem == 0 && ReqTHDT.USE_TIME != null)
                                    {
                                        item.MEDICINES_THDT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Thực hiện đơn thuốc dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(ReqTHDT.USE_TIME ?? 0), FontStyle.Bold);
                                        item.MEDI_THDT_NO_CONCENTRA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Thực hiện đơn thuốc dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(ReqTHDT.USE_TIME ?? 0), FontStyle.Bold);
                                        item.MEDICINES_THDT_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Thực hiện đơn thuốc dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(ReqTHDT.USE_TIME ?? 0), FontStyle.Bold);
                                    }
                                    else
                                    {
                                        item.MEDICINES_THDT___DATA += "";
                                        item.MEDI_THDT_NO_CONCENTRA += "";
                                        item.MEDICINES_THDT_HTU___DATA += "";
                                    }
                                    string fmrData = String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", s1, s2);
                                    item.MEDICINES_THDT___DATA += fmrData;
                                    item.MEDICINES_THDT_HTU___DATA += fmrData;
                                    s1 = string.Concat("- ") + s1;
                                    string dataRepx = fmrData;
                                    string dataHtuRepx = fmrData;
                                    item.MEDI_THDT_NO_CONCENTRA += String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", S1_NoConcentra, s2);

                                    if ((medi.REMEDY_COUNT ?? 0) <= 0)
                                    {
                                        dataRepx += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(" " + medi.TUTORIAL, FontStyle.Italic);
                                        dataRepx += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                        dataHtuRepx += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(" " + medi.HTU_TEXT, FontStyle.Italic);
                                        dataHtuRepx += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                        item.MEDICINES_THDT___DATA += medi.TUTORIAL;
                                        item.MEDICINES_THDT_HTU___DATA += medi.TUTORIAL;
                                        item.MEDI_THDT_NO_CONCENTRA += medi.TUTORIAL;
                                        //if (dem < medicineTHDTs.Count - 1)
                                        //{
                                        item.MEDICINES_THDT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                        item.MEDI_THDT_NO_CONCENTRA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                        item.MEDICINES_THDT_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                        //}
                                        if (!string.IsNullOrEmpty(medi.HTU_TEXT))
                                        {
                                            item.MEDICINES_THDT_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                            item.MEDICINES_THDT_HTU___DATA += medi.HTU_TEXT;
                                        }
                                    }

                                    item.MEDICINE_TYPE_ID = medi.TDL_MEDICINE_TYPE_ID;
                                    dem++;

                                    string dataHtuFullRepx = dataRepx;
                                    if ((medi.REMEDY_COUNT ?? 0) <= 0 && !string.IsNullOrEmpty(medi.HTU_TEXT))
                                    {
                                        dataHtuFullRepx += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(" " + medi.HTU_TEXT, FontStyle.Italic);
                                        dataHtuFullRepx += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    }

                                    lstExpMestMety.Add(new ExpMestMetyReqADO() { INTRUCTION_DATE = medi.INTRUCTION_DATE, INTRUCTION_TIME = medi.INTRUCTION_TIME, INTRUCTION_TIME_STR = medi.INTRUCTION_TIME_STR, MEDICINE_GROUP_NUM_ORDER = medi.MEDICINE_GROUP_NUM_ORDER, NUM_ORDER_BY_USE_FORM = medi.MEDICINE_GROUP_NUM_ORDER ?? -1, TDL_SERVICE_REQ_ID = medi.TDL_SERVICE_REQ_ID, NUM_ORDER = medi.NUM_ORDER, NUMBER_H_N = medi.NUMBER_H_N, TDL_MEDICINE_TYPE_ID = medi.TDL_MEDICINE_TYPE_ID, REMEDY_COUNT = medi.REMEDY_COUNT, ASSIGN_TIME_TO = medi.ASSIGN_TIME_TO, USE_TIME = ReqTHDT.USE_TIME, USE_TIME_TO = medi.USE_TIME_TO, ADVISE = medi.ADVISE, HTU_TEXT = medi.HTU_TEXT, DAY_COUNT = medi.DAY_COUNT, DATA_REPX = dataRepx, DATA_DAY_REPX = dataRepx, DATA_DAY_HTU_REPX = dataHtuRepx, DATA_DAY_HTU_FULL_REPX = dataHtuFullRepx, MEDICINE_TYPE_CODE = medi.MEDICINE_TYPE_CODE });

                                    MMThdt.Add(new ExpMestMetyReqADO() { USE_TIME = ReqTHDT.USE_TIME, MEDICINE_GROUP_NUM_ORDER = medi.MEDICINE_GROUP_NUM_ORDER, NUM_ORDER_BY_USE_FORM = medi.NUM_ORDER_BY_USE_FORM, TDL_SERVICE_REQ_ID = medi.TDL_SERVICE_REQ_ID, NUM_ORDER = medi.NUM_ORDER, NUMBER_H_N = medi.NUMBER_H_N, USING_COUNT_NUMBER = medi.USING_COUNT_NUMBER, TDL_MEDICINE_TYPE_ID = medi.TDL_MEDICINE_TYPE_ID, DATA_REPX = dataRepx, HTU_TEXT = medi.HTU_TEXT });
                                }

                            }
                            #endregion

                            #region Thuốc Pha truyền thực hiện dự trù
                            var medicineInfusion_THDTs = _MediInfusionTHDT != null && _MediInfusionTHDT.Count > 0 ? _MediInfusionTHDT.Where(o => o.USED_FOR_TRACKING_ID == item.ID && o.TDL_SERVICE_REQ_ID == ReqTHDT.ID).ToList() : null;

                            if (medicineInfusion_THDTs == null)
                            {
                                medicineInfusion_THDTs = new List<ExpMestMetyReqADO>();
                            }

                            if (medicineInfusion_THDTs != null && medicineInfusion_THDTs.Count > 0)
                            {
                                var medicineInfusion_THDTGroup = medicineInfusion_THDTs.Where(p => p.TRACKING_ID == item.ID).GroupBy(o => new { o.EXP_MEST_ID, o.MIXED_INFUSION });

                                int checkdem = 0;
                                foreach (var InfusionsGroup in medicineInfusion_THDTGroup)
                                {
                                    string s1 = "", s2 = "";
                                    InfusionsGroup.OrderBy(o => o.IS_MIXED_MAIN ?? 99999).ToList();

                                    var InfusionsList = ProcessSortListExpMestMetyReq(InfusionsGroup.ToList());
                                    foreach (var MediIns in InfusionsList)
                                    {
                                        if (checkdem == 0 && ReqTHDT.USE_TIME != null)
                                        {
                                            item.MEDICINES_INFUSION_THDT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Đơn thuốc pha truyền thực hiện dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(ReqTHDT.USE_TIME ?? 0), FontStyle.Bold);
                                            item.MEDICINES_INFUSION_THDT_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Đơn thuốc pha truyền thực hiện dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(ReqTHDT.USE_TIME ?? 0), FontStyle.Bold);
                                        }

                                        string strAmount = "";

                                        strAmount = ((MediIns.AMOUNT >= 1 && MediIns.AMOUNT < 10) ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(MediIns.AMOUNT) : Inventec.Common.Number.Convert.NumberToStringRoundMax4(MediIns.AMOUNT) + "");
                                        s1 = GetUsedDayCounting(MediIns);
                                        s1 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(" " + MediIns.MEDICINE_TYPE_NAME, FontStyle.Bold);
                                        s1 += " " + MediIns.CONCENTRA;
                                        if (MediIns.IS_MIXED_MAIN != 1)
                                        {
                                            var MixedMain = InfusionsGroup.FirstOrDefault(o => o.IS_MIXED_MAIN == 1);
                                            s1 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br) + (MixedMain != null ? " (Thuốc đi kèm thuốc " + MixedMain.MEDICINE_TYPE_NAME + " " + MediIns.CONCENTRA + ")" : "");
                                        }
                                        s2 = strAmount + " " + MediIns.SERVICE_UNIT_NAME + "/ngày";
                                        string dataRepx = String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", s1, s2);
                                        dataRepx += MediIns.TUTORIAL;
                                        item.MEDICINES_INFUSION_THDT___DATA += dataRepx;
                                        dataRepx += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);

                                        item.MEDICINES_INFUSION_THDT_HTU___DATA += String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", s1, s2);

                                        item.MEDICINES_INFUSION_THDT_HTU___DATA += MediIns.TUTORIAL;
                                        if (!string.IsNullOrEmpty(MediIns.HTU_TEXT))
                                        {
                                            item.MEDICINES_INFUSION_THDT_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                            item.MEDICINES_INFUSION_THDT_HTU___DATA += MediIns.HTU_TEXT;
                                        }

                                        item.MEDICINE_TYPE_ID = MediIns.TDL_MEDICINE_TYPE_ID;
                                        MMThdt.Add(new ExpMestMetyReqADO() { USE_TIME = ReqTHDT.USE_TIME, MEDICINE_GROUP_NUM_ORDER = MediIns.MEDICINE_GROUP_NUM_ORDER, NUM_ORDER_BY_USE_FORM = MediIns.NUM_ORDER_BY_USE_FORM, TDL_SERVICE_REQ_ID = MediIns.TDL_SERVICE_REQ_ID, NUM_ORDER = MediIns.NUM_ORDER, NUMBER_H_N = MediIns.NUMBER_H_N, USING_COUNT_NUMBER = MediIns.USING_COUNT_NUMBER, TDL_MEDICINE_TYPE_ID = MediIns.TDL_MEDICINE_TYPE_ID, DATA_REPX = dataRepx, HTU_TEXT = MediIns.HTU_TEXT });
                                        checkdem++;
                                    }
                                    item.MEDICINES_INFUSION_THDT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                }
                            }
                            #endregion

                            #region ngoài kho thực hiện dự trù
                            var OutStockTHDTs = _ServiceReqMetyADOs != null && _ServiceReqMetyADOs.Count > 0 ? _ServiceReqMetyADOs.Where(o => o.USED_FOR_TRACKING_ID == item.ID && o.SERVICE_REQ_ID == ReqTHDT.ID).ToList() : null;

                            if (OutStockTHDTs == null)
                            {
                                OutStockTHDTs = new List<ServiceReqMetyADO>();
                            }

                            if (OutStockTHDTs != null && OutStockTHDTs.Count > 0)
                            {
                                int dem = 0;
                                OutStockTHDTs = ProcessSortListServiceReqMety(OutStockTHDTs);
                                foreach (var medi in OutStockTHDTs)
                                {
                                    string s1 = "";

                                    s1 += medi.MEDICINE_TYPE_NAME + " ";

                                    decimal? amount = 0;
                                    string strAmount = "";
                                    if (medi.AMOUNT > 0)
                                    {
                                        amount = medi.AMOUNT;
                                    }
                                    strAmount = ((amount >= 1 && amount < 10) ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) : Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) + "");

                                    string s2 = strAmount + " " + medi.SERVICE_UNIT_NAME;

                                    if (dem == 0 && ReqTHDT.USE_TIME != null)
                                    {
                                        item.MEDICINES_OutStock_THDT__DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Thực hiện đơn thuốc mua ngoài dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(ReqTHDT.USE_TIME ?? 0), FontStyle.Bold);
                                        item.MEDICINES_OutStock_THDT_HTU__DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Thực hiện đơn thuốc mua ngoài dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(ReqTHDT.USE_TIME ?? 0), FontStyle.Bold);
                                    }
                                    else
                                    {
                                        item.MEDICINES_OutStock_THDT__DATA += "";
                                        item.MEDICINES_OutStock_THDT_HTU__DATA += "";
                                    }
                                    string dataRepx = String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", s1, s2);
                                    dataRepx += medi.TUTORIAL;
                                    dataRepx += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    item.MEDICINES_OutStock_THDT__DATA += dataRepx;

                                    item.MEDICINES_OutStock_THDT_HTU__DATA += String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", s1, s2);

                                    item.MEDICINES_OutStock_THDT_HTU__DATA += medi.TUTORIAL;
                                    item.MEDICINES_OutStock_THDT_HTU__DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    if (!string.IsNullOrEmpty(medi.HTU_TEXT))
                                    {
                                        item.MEDICINES_OutStock_THDT_HTU__DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                        item.MEDICINES_OutStock_THDT_HTU__DATA += medi.HTU_TEXT;
                                    }

                                    item.MEDICINE_TYPE_ID = medi.MEDICINE_TYPE_ID;

                                    MMThdt.Add(new ExpMestMetyReqADO() { USE_TIME = ReqTHDT.USE_TIME, MEDICINE_GROUP_NUM_ORDER = medi.NUM_ORDER_MEDICINE_GROUP, NUM_ORDER_BY_USE_FORM = medi.NUM_ORDER_MEDICINE_USE_FORM ?? 0, TDL_SERVICE_REQ_ID = medi.SERVICE_REQ_ID, NUM_ORDER = medi.NUM_ORDER, NUMBER_H_N = medi.NUMBER_BY_GROUP, USING_COUNT_NUMBER = null, TDL_MEDICINE_TYPE_ID = medi.MEDICINE_TYPE_ID, DATA_REPX = dataRepx, HTU_TEXT = medi.HTU_TEXT });
                                    dem++;
                                }

                            }
                            #endregion
                        }

                    }
                    #endregion MEDICINES_MERGE_DATE_THDT___DATA
                    MMThdt = DataMedicineGroupByUseTime_Merge(MMThdt);
                    var groupTHDTUseTime = MMThdt.GroupBy(o => Inventec.Common.DateTime.Convert.TimeNumberToDateString(o.USE_TIME ?? 0)).ToList();
                    item.MEDICINES_MERGE_DATE_THDT___DATA = "";
                    item.MEDICINES_MERGE_DATE_THDT_HTU___DATA = "";
                    foreach (var gut in groupTHDTUseTime)
                    {
                        if (gut.Key != null)
                        {
                            item.MEDICINES_MERGE_DATE_THDT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Thực hiện đơn thuốc dự trù ngày " + gut.Key, FontStyle.Bold);
                            item.MEDICINES_MERGE_DATE_THDT_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Thực hiện đơn thuốc dự trù ngày " + gut.Key, FontStyle.Bold);
                        }
                        else
                        {
                            item.MEDICINES_MERGE_DATE_THDT___DATA += "";
                            item.MEDICINES_MERGE_DATE_THDT_HTU___DATA += "";
                        }
                        item.MEDICINES_MERGE_DATE_THDT___DATA += string.Join("", DataMedicineGroupByUseTime_Merge(gut.ToList()).Select(o => o.DATA_REPX));
                        item.MEDICINES_MERGE_DATE_THDT_HTU___DATA += string.Join("", DataMedicineGroupByUseTime_Merge(gut.ToList()).Select(o => o.DATA_REPX + (string.IsNullOrEmpty(o.HTU_TEXT) ? "" : (o.HTU_TEXT + Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br)))));
                    }
                    #region 

                    #endregion


                    #region thực hiện dịch vụ dự trù

                    //if (_ServiceReqTHDT != null && _ServiceReqTHDT.Count > 0 && _ServiceReqTHDT.Exists(o => o.TRACKING_ID == item.ID))
                    //{
                    #region thực hiện dvu cls dự trù
                    //List<ServiceCLS> ServiceAll = new List<ServiceCLS>();
                    //var ClsDuTrus = this._ServiceCLSSplits != null && this._ServiceCLSSplits.Count > 0 ? this._ServiceCLSSplits.Where(o => _ServiceReqTHDT.Exists(ReqTHDT => o.SERVICE_REQ_ID == ReqTHDT.ID && ReqTHDT.USED_FOR_TRACKING_ID == item.ID)).ToList() : null;
                    if (_ServiceClsTHDT != null && _ServiceClsTHDT.Count > 0 && _ServiceClsTHDT.Exists(o => o.TRACKING_ID == item.ID))
                    {
                        //ServiceAll.AddRange(ClsDuTrus);
                        var _ServiceClsTHDTGroupUseTime = _ServiceClsTHDT.Where(o => o.TRACKING_ID == item.ID).OrderBy(o => o.USE_TIME).GroupBy(o => ToUseDateKey3352(o.USE_TIME)).ToList();
                        foreach (var lstService in _ServiceClsTHDTGroupUseTime)
                        {
                            string title = Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Thực hiện dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(lstService.Key ?? 0), FontStyle.Bold);
                            item.SERVICE_CLS_THDT___DATA += title;
                            item.SERVICE_CLS_THDT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                            item.SERVICE_CLS_THDT_X01___DATA += title;
                            item.SERVICE_CLS_THDT_X01___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                            var groupByServiceType = lstService.GroupBy(o => o.TDL_SERVICE_TYPE_ID).ToList();

                            foreach (var serviceType in groupByServiceType)
                            {
                                var namesvt = rdo._ServiceTypes.FirstOrDefault(p => p.ID == serviceType.Key);
                                item.SERVICE_CLS_THDT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(namesvt.SERVICE_TYPE_NAME + ": ", FontStyle.Bold);
                                item.SERVICE_CLS_THDT_X01___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(namesvt.SERVICE_TYPE_NAME + ": ", FontStyle.Bold);
                                List<string> serviceClss = new List<string>();
                                List<string> serviceClss01 = new List<string>();
                                foreach (var service in serviceType.ToList())
                                {
                                    var s1 = (service.SERVICE_NAME ?? service.TDL_SERVICE_NAME) + " ";
                                    decimal? amount = 0;
                                    string strAmount = "";
                                    if (service.AMOUNT > 0)
                                    {
                                        amount = service.AMOUNT;
                                    }

                                    strAmount = ((amount >= 1 && amount < 10) ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) : Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) + "");

                                    serviceClss.Add(string.Format("{0}x{1}", s1, amount));
                                    serviceClss01.Add(string.Format("{0}x{1}", s1, strAmount));
                                    lstServiceCls.Add(new ServiceCLS() { SERVICE_TYPE_NAME = namesvt.SERVICE_TYPE_NAME, SERVICE_NAME = s1, AMOUNT = service.AMOUNT, INSTRUCTION_NOTE = service.INSTRUCTION_NOTE, NUM_ORDER_SERVICE_TYPE = namesvt.NUM_ORDER ?? Int64.MinValue, IsGoupService = service.IsGoupService, USE_TIME = service.USE_TIME, TDL_INTRUCTION_TIME = service.TDL_INTRUCTION_TIME, TDL_SERVICE_UNIT_ID = service.TDL_SERVICE_UNIT_ID, SERVICE_ID = service.SERVICE_ID, serviceSplits = service.serviceSplits, TDL_SERVICE_TYPE_ID = service.TDL_SERVICE_TYPE_ID });

                                }
                                if (serviceClss != null && serviceClss.Count > 0)
                                {
                                    item.SERVICE_CLS_THDT___DATA += string.Join("; ", serviceClss);
                                    item.SERVICE_CLS_THDT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);

                                    item.SERVICE_CLS_THDT_X01___DATA += string.Join("; ", serviceClss01);
                                    item.SERVICE_CLS_THDT_X01___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                }
                            }
                        }
                    }
                    #endregion

                    #region thực hiện dvu tt dự trù
                    //var TtDutrus = this._TTServices != null && this._TTServices.Count > 0 ? this._TTServices.Where(o => _ServiceReqTHDT.Exists(ReqTHDT => o.SERVICE_REQ_ID == ReqTHDT.ID && ReqTHDT.USED_FOR_TRACKING_ID == item.ID)).ToList() : null;
                    if (_ServiceTtTHDT != null && _ServiceTtTHDT.Count > 0 && _ServiceTtTHDT.Exists(o => o.TRACKING_ID == item.ID))
                    {
                        //TtDutrus.ForEach(o => o.USE_TIME = _ServiceReqDuTrus.FirstOrDefault(ReqDT => o.SERVICE_REQ_ID == ReqDT.ID).USE_TIME);
                        //_TTServices = _TTServices.Where(o => !TtDutrus.Exists(p => p.SERVICE_ID == o.SERVICE_ID && p.SERVICE_REQ_ID == o.SERVICE_REQ_ID)).ToList();
                        //ServiceAll.AddRange(TtDutrus);
                        var _ServiceTtTHDTGroupUseTime = _ServiceTtTHDT.Where(o => o.TRACKING_ID == item.ID).OrderBy(o => o.USE_TIME).GroupBy(o => ToUseDateKey3352(o.USE_TIME)).ToList();

                        foreach (var lstService in _ServiceTtTHDTGroupUseTime)
                        {
                            string title = Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Thực hiện dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(lstService.Key ?? 0), FontStyle.Bold);
                            item.TT_SERVICE_THDT___DATA += title;
                            item.TT_SERVICE_THDT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                            var groupByServiceType = lstService.GroupBy(o => o.TDL_SERVICE_TYPE_ID).ToList();

                            foreach (var serviceType in groupByServiceType)
                            {
                                var namesvt = rdo._ServiceTypes.FirstOrDefault(p => p.ID == serviceType.Key);
                                item.TT_SERVICE_THDT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(namesvt.SERVICE_TYPE_NAME + ": ", FontStyle.Bold);
                                List<string> serviceTts = new List<string>();
                                foreach (var service in serviceType.ToList())
                                {
                                    var s1 = (service.SERVICE_NAME ?? service.TDL_SERVICE_NAME) + " ";

                                    serviceTts.Add(string.Format("{0}", s1));
                                    lstServiceCls.Add(new ServiceCLS() { SERVICE_TYPE_NAME = namesvt.SERVICE_TYPE_NAME, SERVICE_NAME = s1, AMOUNT = service.AMOUNT, INSTRUCTION_NOTE = service.INSTRUCTION_NOTE, NUM_ORDER_SERVICE_TYPE = namesvt.NUM_ORDER ?? Int64.MinValue, IsGoupService = service.IsGoupService, USE_TIME = service.USE_TIME, TDL_INTRUCTION_TIME = service.TDL_INTRUCTION_TIME, TDL_SERVICE_UNIT_ID = service.TDL_SERVICE_UNIT_ID, SERVICE_ID = service.SERVICE_ID, serviceSplits = service.serviceSplits, TDL_SERVICE_TYPE_ID = service.TDL_SERVICE_TYPE_ID });

                                }
                                if (serviceTts != null && serviceTts.Count > 0)
                                {
                                    item.TT_SERVICE_THDT___DATA += string.Join("; ", serviceTts);
                                    item.TT_SERVICE_THDT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                }
                            }
                        }
                    }

                    #endregion

                    #region Group Dự trù về theo ngày
                    //if (ServiceAll != null && ServiceAll.Count > 0)
                    //{
                    //    var groupServiceByUseTime = ServiceAll.GroupBy(o => o.USE_TIME).ToList();
                    //    foreach (var svs in groupServiceByUseTime)
                    //    {
                    //        int demService = 0;
                    //        foreach (var service in svs)
                    //        {
                    //            bool IsCls = ClsDuTrus.Exists(o => o.SERVICE_ID == service.SERVICE_ID);
                    //            string s1 = "";

                    //            s1 += (service.SERVICE_NAME ?? service.TDL_SERVICE_NAME) + " ";
                    //            decimal? amount = 0;
                    //            string strAmount = "";
                    //            if (service.AMOUNT > 0)
                    //            {
                    //                amount = service.AMOUNT;
                    //            }

                    //            strAmount = ((amount >= 1 && amount < 10) ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) : Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) + "");

                    //            string s2 = strAmount;
                    //            if (demService == 0)
                    //            {
                    //                string title = Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Thực hiện dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(svs.Key ?? 0), FontStyle.Bold);
                    //                if (IsCls)
                    //                    item.SERVICE_CLS_THDT___DATA += title;
                    //                else
                    //                    item.TT_SERVICE_THDT___DATA += title;
                    //            }
                    //            string content = String.Format("<table><tr><td style =\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0}</td></span><td style =\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", s1, s2);
                    //            if (IsCls)
                    //            {
                    //                item.SERVICE_CLS_THDT___DATA += content;
                    //                item.SERVICE_CLS_THDT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                    //            }
                    //            else
                    //            {
                    //                item.TT_SERVICE_THDT___DATA += content;
                    //                item.TT_SERVICE_THDT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                    //            }
                    //            demService++;
                    //        }
                    //    }
                    //}
                    #endregion
                    //}
                    #endregion


                    item.MOBA_IMP_MEST_MEDICINE__DATA = "";
                    item.MOBA_IMP_MEST_MEDICINE_ACIN__DATA = "";
                    item.MOBA_IMP_MEST_MATERIAL__DATA = "";
                    item.MOBA_IMP_MEST_BLOOD__DATA = "";
                    #region thuoc hoan tra

                    if (this._ImpMestMedicineADOs != null && this._ImpMestMedicineADOs.Count > 0)
                    {
                        var impMestMedicineAPIs_G = this._ImpMestMedicineADOs.Where(o => o.TRACKING_ID == item.ID).ToList().GroupBy(o => o.TRACKING_ID);

                        foreach (var impMestMedicine in impMestMedicineAPIs_G)
                        {
                            long? IntructionTime = 0;
                            long? UseTime = null;
                            var impMestMedicine_S = impMestMedicine.OrderBy(p => p.USE_TIME_OLD ?? 99999999999999).ThenBy(o => o.INTRUCTION_TIME_OLD ?? 99999999999999).ToList();
                            impMestMedicine_S = ProcessSortListImpMestMedicine(impMestMedicine_S);
                            foreach (var IMedi in impMestMedicine_S)
                            {
                                string s1 = "", s2 = "";
                                if (IMedi.USE_TIME_OLD != null)
                                {
                                    if (UseTime == null || UseTime != IMedi.USE_TIME_OLD)
                                    {
                                        UseTime = IMedi.USE_TIME_OLD;
                                        item.MOBA_IMP_MEST_MEDICINE__DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Hoàn trả thuốc dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(UseTime ?? 0), FontStyle.Bold);
                                        item.MOBA_IMP_MEST_MEDICINE_ACIN__DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Hoàn trả thuốc dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(UseTime ?? 0), FontStyle.Bold);
                                    }
                                }
                                else if (IMedi.INTRUCTION_TIME_OLD != null)
                                {
                                    if (IntructionTime == null || IntructionTime != IMedi.INTRUCTION_TIME_OLD)
                                    {
                                        IntructionTime = IMedi.INTRUCTION_TIME_OLD;
                                        item.MOBA_IMP_MEST_MEDICINE__DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Hoàn trả thuốc sử dụng ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(IntructionTime ?? 0), FontStyle.Bold);
                                        item.MOBA_IMP_MEST_MEDICINE_ACIN__DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Hoàn trả thuốc sử dụng ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(IntructionTime ?? 0), FontStyle.Bold);
                                    }
                                }
                                s1 = IMedi.MEDICINE_TYPE_NAME;
                                string s = "";
                                if (!string.IsNullOrEmpty(IMedi.ACTIVE_INGR_BHYT_NAME))
                                {
                                    s = " (" + IMedi.ACTIVE_INGR_BHYT_NAME + ")";
                                }
                                s1 += " " + IMedi.CONCENTRA;
                                s2 = Inventec.Common.Number.Convert.NumberToStringRoundMax4(IMedi.AMOUNT) + " " + IMedi.SERVICE_UNIT_NAME;
                                item.MOBA_IMP_MEST_MEDICINE__DATA += String.Format("<table><tr><td width=\"650\" text-align=\"left\" align=\"left\">{0}</td></span><td text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", s1, s2);
                                item.MOBA_IMP_MEST_MEDICINE_ACIN__DATA += String.Format("<table><tr><td width=\"650\" text-align=\"left\" align=\"left\">{0}{1}</td></span><td text-align=\"right\" align=\"right\" width=\"150\">{2}</td></tr></table>", s1,s, s2);

                                item.MEDICINE_TYPE_ID = IMedi.MEDICINE_TYPE_ID;
                            }
                        }
                    }

                    if (this._ImpMestMaterialADOs != null && this._ImpMestMaterialADOs.Count > 0)
                    {
                        var impMestMaterialAPIs_G = this._ImpMestMaterialADOs.Where(o => o.TRACKING_ID == item.ID).ToList().GroupBy(o => o.TRACKING_ID);

                        foreach (var impMestMaterial in impMestMaterialAPIs_G)
                        {
                            long? IntructionTime = 0;
                            long? UseTime = null;
                            var impMestMaterial_S = impMestMaterial.OrderBy(p => p.USE_TIME_OLD ?? 99999999999999).ThenBy(o => o.INTRUCTION_TIME_OLD ?? 99999999999999).ToList();
                            foreach (var IMate in impMestMaterial_S)
                            {
                                string s1 = "", s2 = "";
                                if (IMate.USE_TIME_OLD != null)
                                {
                                    if (UseTime == null || UseTime != IMate.USE_TIME_OLD)
                                    {
                                        UseTime = IMate.USE_TIME_OLD;
                                        item.MOBA_IMP_MEST_MATERIAL__DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Hoàn trả vật tư dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(UseTime ?? 0), FontStyle.Bold);
                                    }
                                }
                                else if (IMate.INTRUCTION_TIME_OLD != null)
                                {
                                    if (IntructionTime == null || IntructionTime != IMate.INTRUCTION_TIME_OLD)
                                    {
                                        IntructionTime = IMate.INTRUCTION_TIME_OLD;
                                        item.MOBA_IMP_MEST_MATERIAL__DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Hoàn trả vật tư sử dụng ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(IntructionTime ?? 0), FontStyle.Bold);
                                    }
                                }
                                s1 = IMate.MATERIAL_TYPE_NAME;
                                s2 = Inventec.Common.Number.Convert.NumberToStringRoundMax4(IMate.AMOUNT) + " " + IMate.SERVICE_UNIT_NAME;
                                item.MOBA_IMP_MEST_MATERIAL__DATA += String.Format("<table><tr><td width=\"650\" text-align=\"left\" align=\"left\">{0}</td></span><td text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", s1, s2);
                            }
                        }
                    }

                    if (this._ImpMestBloodADOs != null && this._ImpMestBloodADOs.Count > 0)
                    {
                        var ImpMestBloodAPIs_G = this._ImpMestBloodADOs.Where(o => o.TRACKING_ID == item.ID).ToList().GroupBy(o => o.TRACKING_ID);

                        foreach (var impMestBlood in ImpMestBloodAPIs_G)
                        {
                            long? IntructionTime = 0;
                            long? UseTime = null;
                            var impMestBlood_S = impMestBlood.OrderBy(p => p.USE_TIME_OLD ?? 99999999999999).ThenBy(o => o.INTRUCTION_TIME_OLD ?? 99999999999999).ToList();
                            foreach (var IBlood in impMestBlood_S)
                            {
                                string s1 = "", s2 = "";
                                if (IBlood.USE_TIME_OLD != null)
                                {
                                    if (UseTime == null || UseTime != IBlood.USE_TIME_OLD)
                                    {
                                        UseTime = IBlood.USE_TIME_OLD;
                                        item.MOBA_IMP_MEST_BLOOD__DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Hoàn trả máu dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(UseTime ?? 0), FontStyle.Bold);
                                    }
                                }
                                else if (IBlood.INTRUCTION_TIME_OLD != null)
                                {
                                    if (IntructionTime == null || IntructionTime != IBlood.INTRUCTION_TIME_OLD)
                                    {
                                        IntructionTime = IBlood.INTRUCTION_TIME_OLD;
                                        item.MOBA_IMP_MEST_BLOOD__DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Hoàn trả máu sử dụng ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(IntructionTime ?? 0), FontStyle.Bold);
                                    }
                                }
                                s1 = IBlood.BLOOD_TYPE_NAME;
                                s2 = Inventec.Common.Number.Convert.NumberToStringRoundMax4(IBlood.VOLUME) + " " + IBlood.SERVICE_UNIT_NAME;
                                item.MOBA_IMP_MEST_BLOOD__DATA += String.Format("<table><tr><td width=\"650\" text-align=\"left\" align=\"left\">{0}</td></span><td text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", s1, s2);
                            }
                        }
                    }
                    #endregion

                    //- Lấy tất cả các đơn điều trị đã được chỉ định mà có ngày dùng lớn hơn hoặc bằng thời gian tờ điều trị:
                    //+ SERVICE_REQ_TYPE_ID = IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__DONDT
                    //+ INTRUCTION_DATE < TRACKING_DATE (từ tracking_time suy ra tracking_date)
                    //+ USE_TIME_TO (trong his_exp_mest_medicine) >= TRACKING_TIME
                    //+ SERVICE_REQ_STT_ID = 3
                    //- Nếu có thì đổ dữ liệu ra key với cấu trúc: Tên thuốc và hướng dẫn sử dụng (lấy từ TUTORIAL trong HIS_EXP_MEST_MEDICINE) hiển thị trên 2 dòng:
                    //vd:
                    //- Mỡ Vaselin
                    //Bôi da ngày 3 - 4 lần                 

                    item.PRE_MEDICINE = "";
                    item.PRE_MEDICINE_OUT_TRACKING = "";
                    item.PRE_MEDICINE_OUT_TRACKING_ACIN = "";

                    var dtTrackingDate = Inventec.Common.DateTime.Convert.TimeNumberToSystemDateTime(item.TRACKING_TIME).Value;

                    var serviceReqDDTs = (ServiceReq != null && ServiceReq.Count > 0) ?
                       ServiceReq.Where(o => o.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__DONDT
                           && o.INTRUCTION_TIME < Inventec.Common.TypeConvert.Parse.ToInt64(dtTrackingDate.ToString("yyyyMMdd") + "000000")
                           && o.SERVICE_REQ_STT_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_STT.ID__HT).ToList()
                       : null;
                    LogSystem.Info("serviceReqDDTs: " + LogUtil.TraceData("serviceReqDDTs: ", serviceReqDDTs));

                    //var serviceReqDDTs = (_ServiceReqs != null && _ServiceReqs.Count > 0) ?
                    //    _ServiceReqs.Where(o => o.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__DONDT
                    //        && o.INTRUCTION_DATE < Inventec.Common.TypeConvert.Parse.ToInt64(dtTrackingDate.ToString("yyyyMMdd") + "000000")
                    //        && o.SERVICE_REQ_STT_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_STT.ID__HT).ToList()
                    //    : null;

                    if (serviceReqDDTs != null && serviceReqDDTs.Count > 0)
                    {
                        //1.Lay tu danh sach yeu cau
                        foreach (var itemByServiceReq in serviceReqDDTs)
                        {
                            var itemExpMest = rdo._DicHisExpMests.ContainsKey(itemByServiceReq.ID) ? rdo._DicHisExpMests[itemByServiceReq.ID] : null;

                            if (itemExpMest == null)       
                                continue;

                            List<ExpMestMedicineADO> _expMestMedicines = new List<ExpMestMedicineADO>();
                            if (rdo._DicExpMestMedicines.ContainsKey(itemExpMest.ID))
                            {
                                foreach (var iem in rdo._DicExpMestMedicines[itemExpMest.ID].ToList())
                                {
                                    ExpMestMedicineADO Ado = new ExpMestMedicineADO(iem, rdo._MedicineTypes);
                                    _expMestMedicines.Add(Ado);
                                }
                            }

                            if (_expMestMedicines != null && _expMestMedicines.Count > 0)
                            {
                                _expMestMedicines = _expMestMedicines.Where(o => o.USE_TIME_TO >= item.TRACKING_TIME).OrderBy(p => p.NUM_ORDER).ToList();
                                _expMestMedicines = ProcessSortListExpMestMedicine(_expMestMedicines);

                                foreach (var emmedi in _expMestMedicines)
                                {
                                    var medicineTypeName = rdo._MedicineTypes.FirstOrDefault(p => p.ID == emmedi.TDL_MEDICINE_TYPE_ID);

                                    if (medicineTypeName != null)
                                    {
                                        string s1 = "", s2 = "";

                                        s1 += " " + medicineTypeName.ACTIVE_INGR_BHYT_NAME;
                                        s1 += " " + medicineTypeName.CONCENTRA;
                                        s2 = emmedi.TUTORIAL;
                                        string s1Acin = medicineTypeName.MEDICINE_TYPE_NAME;
                                        if (!string.IsNullOrEmpty(medicineTypeName.ACTIVE_INGR_BHYT_NAME))
                                        {
                                            s1Acin += " (" + medicineTypeName.ACTIVE_INGR_BHYT_NAME + ")";
                                        }
                                        s1Acin += " " + medicineTypeName.CONCENTRA;
                                        item.PRE_MEDICINE += String.Format("<table><tr><td width=\"650\" text-align=\"left\" align=\"left\">- {0}</td></span></tr><tr><td text-align=\"right\" align=\"left\" width=\"650\">{1}</td></tr></table>", s1, s2);
                                        
                                        if (itemByServiceReq.TRACKING_ID != _tracking.ID &&
                                            itemByServiceReq.USED_FOR_TRACKING_ID != _tracking.ID &&
                                            itemByServiceReq.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__DONDT &&
                                            itemByServiceReq.SERVICE_REQ_STT_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_STT.ID__HT)
                                        {
                                            item.PRE_MEDICINE_OUT_TRACKING += String.Format("<table><tr><td width=\"650\" text-align=\"left\" align=\"left\">- {0}</td></span></tr><tr><td text-align=\"right\" align=\"left\" width=\"650\">{1}</td></tr></table>", s1, s2);
                                            item.PRE_MEDICINE_OUT_TRACKING_ACIN += String.Format("<table><tr><td width=\"650\" text-align=\"left\" align=\"left\">- {0}</td></span></tr><tr><td text-align=\"right\" align=\"left\" width=\"650\">{1}</td></tr></table>", s1Acin, s2);
                                        }
                                    }

                                    
                                    item.MEDICINE_TYPE_ID = emmedi.TDL_MEDICINE_TYPE_ID;
                                }
                            }
                        }
                    }

                    //RemedyCount

                    var medicineDY = medicines != null && medicines.Count > 0 ? medicines.Where(o => (o.REMEDY_COUNT ?? 0) > 0).ToList() : null;
                    var listRemedyCountADOs = this._RemedyCountADOs != null && this._RemedyCountADOs.Count > 0 ? this._RemedyCountADOs.Where(o => o.TRACKING_ID == item.ID).ToList() : null;
                    if (listRemedyCountADOs != null && listRemedyCountADOs.Count > 0)
                    {
                        item.REMEDY_COUNT___DATA = "";
                        item.REMEDY_COUNT___DATA1 = "";
                        item.MEDICINES_DONG___DATA = "";
                        item.MEDICINES_DONG_DETAIL___DATA = "";
                        item.MEDICINES_DONG_HTU___DATA = "";
                        int dem = 0;
                        foreach (var item1 in listRemedyCountADOs)
                        {
                            if (medicineDY != null && medicineDY.Count > 0)
                            {
                                var DongYExp_Mest = medicineDY.Where(o => o.EXP_MEST_ID == item1.EXP_MEST_ID).ToList();
                                if (DongYExp_Mest != null && DongYExp_Mest.Count > 0)
                                {
                                    int dem1 = 0;
                                    DongYExp_Mest = ProcessSortListExpMestMetyReq(DongYExp_Mest);
                                    List<MedicineDongY> meys = new List<MedicineDongY>();
                                    foreach (var DY in DongYExp_Mest)
                                    {
                                        string s1 = "";

                                        s1 += "- " + DY.MEDICINE_TYPE_NAME;
                                        s1 += "" + DY.ACTIVE_INGR_BHYT_NAME;
                                        s1 += " " + DY.CONCENTRA;
                                        decimal? amount = 0;
                                        string strAmount = "";
                                        amount = DY.Amount_By_Remedy_Count;

                                        if (DY.MEDICINE_GROUP_ID == IMSys.DbConfig.HIS_RS.HIS_MEDICINE_GROUP.ID__GN || DY.MEDICINE_GROUP_ID == IMSys.DbConfig.HIS_RS.HIS_MEDICINE_GROUP.ID__HT)//GayNghien..2.4 //HuongThan..2.5
                                        {
                                            strAmount = ((amount >= 1 && amount < 10) ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) : Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) + "") + " (" + Inventec.Common.String.Convert.CurrencyToVneseString(Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0)) + ")";
                                        }
                                        else
                                        {
                                            strAmount = ((amount >= 1 && amount < 10) ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) : Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount ?? 0) + "");
                                        }

                                        string s2 = strAmount + " " + DY.SERVICE_UNIT_NAME;

                                        var stringFormat = String.Format("<table><tr><td width=\"650\" text-align=\"left\" align=\"left\">{0}</td></span><td text-align=\"right\" align=\"right\" width=\"150\">{1}</td></tr></table>", s1, s2);
                                        meys.Add(new MedicineDongY() { ServiceReqId = DY.TDL_SERVICE_REQ_ID ?? 0, Content = stringFormat });
                                        item.MEDICINES_DONG___DATA += stringFormat;
                                        item.MEDICINES_DONG_HTU___DATA += stringFormat;
                                        if (dem1 == DongYExp_Mest.Count - 1)
                                        {
                                            if ((item1.REMEDY_COUNT ?? 0) > 0)
                                            {
                                                item.MEDICINES_DONG___DATA += "Liều 1 thang x " + item1.DAY_COUNT * item1.REMEDY_COUNT + " thang";
                                                item.MEDICINES_DONG___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                                item.MEDICINES_DONG___DATA += item1.TUTORIAL_REMEDY;
                                                item.MEDICINES_DONG___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);


                                                item.MEDICINES_DONG_HTU___DATA += "Liều 1 thang x " + item1.DAY_COUNT * item1.REMEDY_COUNT + " thang";
                                                item.MEDICINES_DONG_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                                item.MEDICINES_DONG_HTU___DATA += item1.TUTORIAL_REMEDY;
                                                item.MEDICINES_DONG_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                            }
                                        }
                                        item.MEDICINES_DONG_HTU___DATA += DY.HTU_TEXT;
                                        item.MEDICINES_DONG_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                        item.MEDICINE_TYPE_ID = DY.TDL_MEDICINE_TYPE_ID;
                                        dem1++;
                                    }
                                    string PreDetail = null;
                                    string AfterDetail = null;
                                    if (rdo._DicServiceReqs != null && rdo._DicServiceReqs.Count > 0)
                                    {
                                        var serviceReqList = rdo._DicServiceReqs.Values.Where(p => DongYExp_Mest.Select(o => o.TDL_SERVICE_REQ_ID).ToList().Exists(o => o == p.ID)).ToList();
                                        foreach (var serviceReq in serviceReqList)
                                        {
                                            if (serviceReq != null && serviceReq.SERVICE_REQ_TYPE_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_TYPE.ID__DONDT && (item1.REMEDY_COUNT ?? 0) > 0 && serviceReq.ASSIGN_TIME_TO > serviceReq.INTRUCTION_TIME)
                                            {
                                                var title = string.Format("Bài thuốc sử dụng từ ngày {0} đến {1}", Inventec.Common.DateTime.Convert.TimeNumberToDateString(serviceReq.INTRUCTION_TIME), Inventec.Common.DateTime.Convert.TimeNumberToDateString(serviceReq.ASSIGN_TIME_TO ?? 0));
                                                //if (item.MEDICINES_DONG_DETAIL___DATA.IndexOf(title) < 0)
                                                //{
                                                PreDetail += title;
                                                PreDetail += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                                //}

                                                long assignTimeTo = serviceReq.ASSIGN_TIME_TO ?? 0;
                                                long intructionTime = serviceReq.INTRUCTION_TIME;
                                                if (assignTimeTo > 0 && intructionTime > 0)
                                                {
                                                    DateTime dtIntructionTime = Inventec.Common.DateTime.Convert.TimeNumberToSystemDateTime(Int64.Parse(intructionTime.ToString().Substring(0, 8) + "000000")) ?? DateTime.Now;
                                                    DateTime dtassignTimeTo = Inventec.Common.DateTime.Convert.TimeNumberToSystemDateTime(Int64.Parse(assignTimeTo.ToString().Substring(0, 8) + "000000")) ?? DateTime.Now;
                                                    TimeSpan ts = new TimeSpan();
                                                    ts = (TimeSpan)(dtassignTimeTo - dtIntructionTime);
                                                    if (ts != null && ts.Days >= 0)
                                                    {
                                                        AfterDetail = string.Format("x {0} thang", item1.DAY_COUNT * item1.REMEDY_COUNT * (ts.Days + 1));
                                                    }
                                                }
                                                AfterDetail += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                            }

                                            if (meys.Exists(o => o.ServiceReqId == serviceReq.ID))
                                            {
                                                item.MEDICINES_DONG_DETAIL___DATA += string.Format("{0}{1}{2}", PreDetail, string.Join("", meys.Where(o => o.ServiceReqId == serviceReq.ID).Select(o => o.Content)), AfterDetail);
                                                if (!string.IsNullOrEmpty(serviceReq.ADVISE))
                                                {
                                                    item.MEDICINES_DONG_DETAIL___DATA += serviceReq.ADVISE;
                                                    item.MEDICINES_DONG_DETAIL___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                                }
                                            }
                                        }
                                    }
                                }
                            }

                            if (item1.PRESCRIPTION_TYPE_ID == 2)
                            {
                                item.REMEDY_COUNT___DATA1 += String.Format("Đơn {0} thang: {1}", item1.REMEDY_COUNT, item1.TUTORIAL_REMEDY);
                            }
                            if ((item1.REMEDY_COUNT ?? 0) > 0)
                            {
                                item.REMEDY_COUNT___DATA += "Liều 1 thang x " + item1.DAY_COUNT;
                                item.REMEDY_COUNT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                item.REMEDY_COUNT___DATA += item1.TUTORIAL_REMEDY;
                            }
                            if (dem < listRemedyCountADOs.Count - 1)
                            {
                                if (!String.IsNullOrEmpty(item.REMEDY_COUNT___DATA))
                                {
                                    item.REMEDY_COUNT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                }
                                if (!String.IsNullOrEmpty(item.REMEDY_COUNT___DATA1))
                                {
                                    item.REMEDY_COUNT___DATA1 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                }
                            }
                            dem++;
                        }
                    }



                    //MedicalInstruction
                    var listMedicalInstructions = this._MedicalInstructions != null && this._MedicalInstructions.Count > 0 ? this._MedicalInstructions.Where(o => o.TRACKING_ID == item.ID).ToList() : null;
                    item.MEDICAL_INSTRUCTION___DATA = "";
                    if (listMedicalInstructions != null && listMedicalInstructions.Count > 0)
                    {
                        int dem = 0;
                        foreach (var item1 in listMedicalInstructions)
                        {
                            item.MEDICAL_INSTRUCTION___DATA += item1.MEDICAL_INSTRUCTION;
                            if (dem < listMedicalInstructions.Count - 1)
                            {
                                item.MEDICAL_INSTRUCTION___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                            }
                            dem++;
                        }
                    }

                    //_Bloods
                    var listBloodss = this._Bloods != null && this._Bloods.Count > 0 ? this._Bloods.Where(o => o.TRACKING_ID == item.ID).GroupBy(o => new { o.BLOOD_TYPE_ID, o.BLOOD_ABO_ID, o.BLOOD_RH_ID, o.DOSAGE, o.TUTORIAL, o.TRANSFUSION_SPEED }).ToList() : null;
                    item.BLOOD___DATA = "";
                    if (listBloodss != null && listBloodss.Count > 0)
                    {
                        int dem = 0;
                        foreach (var listBloods in listBloodss)
                        {
                            if (listBloods.Select(o => o.TDL_INTRUCTION_DATE).Distinct().Count() == 1)
                            {
                                foreach (var item1 in listBloods)
                                {
                                    item.BLOOD___DATA += item1.TDL_SERVICE_NAME;

                                    if (!String.IsNullOrEmpty(item1.BLOOD_ABO_CODE))
                                    {
                                        item.BLOOD___DATA += " (" + item1.BLOOD_ABO_CODE;

                                        if (!String.IsNullOrEmpty(item1.BLOOD_RH_CODE))
                                        {
                                            item.BLOOD___DATA += item1.BLOOD_RH_CODE;
                                        }

                                        item.BLOOD___DATA += ")";
                                    }

                                    item.BLOOD___DATA += " * " + item1.AMOUNT + " Đơn vị";

                                    if (item1.VOLUME.HasValue && item1.VOLUME.Value > 0)
                                    {
                                        item.BLOOD___DATA += " - " + Inventec.Common.Number.Convert.NumberToStringRoundMax4(item1.VOLUME.Value) + " ml";
                                    }

                                    string bloodUsage = "";
                                    if (!String.IsNullOrEmpty(item1.DOSAGE))
                                    {
                                        bloodUsage += item1.DOSAGE;
                                    }
                                    if (!String.IsNullOrEmpty(item1.TUTORIAL))
                                    {
                                        bloodUsage += (String.IsNullOrEmpty(bloodUsage) ? "" : " ") + item1.TUTORIAL;
                                    }
                                    string bloodSpeed = SpeedSuffix(item1.TRANSFUSION_SPEED);
                                    if (!String.IsNullOrEmpty(bloodSpeed))
                                    {
                                        bloodUsage += (String.IsNullOrEmpty(bloodUsage) ? "" : " ") + bloodSpeed.Trim();
                                    }
                                    if (!String.IsNullOrEmpty(bloodUsage))
                                    {
                                        item.BLOOD___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                        item.BLOOD___DATA += bloodUsage;
                                    }

                                    item.BLOOD___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);


                                    if (dem < listBloods.ToList().Count - 1)
                                    {
                                        item.BLOOD___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    }
                                    dem++;
                                }
                            }
                            else
                            {
                                foreach (var item1 in listBloods)
                                {
                                    if (item1.INTRUCTION_DATE_STR > 0)
                                    {
                                        item.BLOOD___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Ngày y lệnh: " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(item1.INTRUCTION_DATE_STR), FontStyle.Bold) + Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    }

                                    item.BLOOD___DATA += item1.TDL_SERVICE_NAME;

                                    if (!String.IsNullOrEmpty(item1.BLOOD_ABO_CODE))
                                    {
                                        item.BLOOD___DATA += " (" + item1.BLOOD_ABO_CODE;

                                        if (!String.IsNullOrEmpty(item1.BLOOD_RH_CODE))
                                        {
                                            item.BLOOD___DATA += item1.BLOOD_RH_CODE;
                                        }

                                        item.BLOOD___DATA += ")";
                                    }

                                    item.BLOOD___DATA += " * " + item1.AMOUNT + " Đơn vị";

                                    if (item1.VOLUME.HasValue && item1.VOLUME.Value > 0)
                                    {
                                        item.BLOOD___DATA += " - " + Inventec.Common.Number.Convert.NumberToStringRoundMax4(item1.VOLUME.Value) + " ml";
                                    }

                                    string bloodUsage = "";
                                    if (!String.IsNullOrEmpty(item1.DOSAGE))
                                    {
                                        bloodUsage += item1.DOSAGE;
                                    }
                                    if (!String.IsNullOrEmpty(item1.TUTORIAL))
                                    {
                                        bloodUsage += (String.IsNullOrEmpty(bloodUsage) ? "" : " ") + item1.TUTORIAL;
                                    }
                                    string bloodSpeed = SpeedSuffix(item1.TRANSFUSION_SPEED);
                                    if (!String.IsNullOrEmpty(bloodSpeed))
                                    {
                                        bloodUsage += (String.IsNullOrEmpty(bloodUsage) ? "" : " ") + bloodSpeed.Trim();
                                    }
                                    if (!String.IsNullOrEmpty(bloodUsage))
                                    {
                                        item.BLOOD___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                        item.BLOOD___DATA += bloodUsage;
                                    }

                                    item.BLOOD___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);

                                    if (dem < listBloods.ToList().Count - 1)
                                    {
                                        item.BLOOD___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    }
                                    dem++;
                                }
                            }
                        }
                    }

                    //MEDICINE_LINE___DATA
                    var listMedicineLineADOs = this.MedicineLineADOs != null && this.MedicineLineADOs.Count > 0 ? this.MedicineLineADOs.Where(o => o.TRACKING_ID == item.ID).ToList() : null;
                    item.MEDICINE_LINE___DATA = "";
                    if (listMedicineLineADOs != null && listMedicineLineADOs.Count > 0)
                    {
                        int dem = 0;
                        foreach (var item1 in listMedicineLineADOs)
                        {
                            item.MEDICINE_LINE___DATA += item1.MEDICINE_LINE_NAME;
                            if (dem < listMedicineLineADOs.Count - 1)
                            {
                                item.MEDICINE_LINE___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                            }
                            dem++;
                        }
                    }

                    var materials = this._ExpMestMatyReqADOs != null && this._ExpMestMatyReqADOs.Count > 0 ? this._ExpMestMatyReqADOs.Where(o => o.TRACKING_ID == item.ID).ToList() : null;
                    item.MATERIAL___DATA = "";
                    //item.ExpMestMatyReqADOs = new List<ExpMestMatyReqADO>();
                    //item.ExpMestMatyReqADOs = materials;
                    //ServiceReqMaty
                    var listServiceReqMatyADOs = this._ServiceReqMatyADOs != null && this._ServiceReqMatyADOs.Count > 0 ? this._ServiceReqMatyADOs.Where(o => o.TRACKING_ID == item.ID).ToList() : null;
                    if (listServiceReqMatyADOs != null && listServiceReqMatyADOs.Count > 0)
                    {
                        if (materials == null)
                            materials = new List<ExpMestMatyReqADO>();
                        foreach (var item1 in listServiceReqMatyADOs)
                        {
                            materials.Insert(materials.Count, new ExpMestMatyReqADO()
                            {
                                MATERIAL_TYPE_NAME = item1.MATERIAL_TYPE_NAME,
                                AMOUNT = item1.AMOUNT,
                                TUTORIAL = item1.TUTORIAL,
                                NUM_ORDER = item1.NUM_ORDER,
                                SERVICE_UNIT_NAME = String.IsNullOrEmpty(item1.SERVICE_UNIT_NAME) ? item1.UNIT_NAME : item1.SERVICE_UNIT_NAME,
                                TRACKING_ID = item1.TRACKING_ID,
                                HTU_TEXT = item1.HTU_TEXT
                            });
                        }
                    }
                    if (materials != null && materials.Count > 0)
                    {
                        int dem = 0;
                        foreach (var item1 in materials)
                        {
                            var left = Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(item1.MATERIAL_TYPE_NAME, FontStyle.Bold);

                            // Số lượng + đơn vị (zero-pad như thuốc)
                            var amt = (item1.AMOUNT >= 1 && item1.AMOUNT < 10)
                                ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(item1.AMOUNT)
                                : Inventec.Common.Number.Convert.NumberToStringRoundMax4(item1.AMOUNT) + "";
                            var right = amt + " " + item1.SERVICE_UNIT_NAME;

                            // Layout 2 cột như thuốc
                            var row = string.Format(
                                "<table><tr>" +
                                "<td style=\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0}</td>" +
                                "<td style=\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{1}</td>" +
                                "</tr></table>", left, right);

                            item.MATERIAL___DATA += item1.MATERIAL_TYPE_NAME + "  x " + Inventec.Common.Number.Convert.NumberToStringRoundMax4(item1.AMOUNT);
                            item.MATERIAL_HTU___DATA += item1.MATERIAL_TYPE_NAME + "  x " + Inventec.Common.Number.Convert.NumberToStringRoundMax4(item1.AMOUNT);
                            item.MATERIAL_HTU_UNIT___DATA += row;
                            if (!string.IsNullOrEmpty(item1.HTU_TEXT))
                            {
                                item.MATERIAL_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                item.MATERIAL_HTU___DATA += item1.HTU_TEXT;
                                item.MATERIAL_HTU_UNIT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                item.MATERIAL_HTU_UNIT___DATA += item1.HTU_TEXT;
                            }
                            if (dem < materials.Count - 1)
                            {
                                item.MATERIAL___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                item.MATERIAL_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                item.MATERIAL_HTU_UNIT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                            }
                            dem++;
                        }
                    }
                    #region vật tư dự trù
                    item.MATERIAL_DuTru___DATA = "";
                    foreach (var ReqDuTru in _ServiceReqDuTrus)
                    {
                        if (ReqDuTru.TRACKING_ID == item.ID && ReqDuTru.IS_NOT_SHOW_MEDICINE_TRACKING == 1)
                        {
                            var materialDuTrus = this._ExpMestMatyReqADOsDuTru != null && this._ExpMestMatyReqADOsDuTru.Count > 0 ? this._ExpMestMatyReqADOsDuTru.Where(o => o.TRACKING_ID == item.ID && o.TDL_SERVICE_REQ_ID == ReqDuTru.ID).ToList() : null;


                            if (materialDuTrus != null && materialDuTrus.Count > 0)
                            {
                                int dem = 0;
                                foreach (var item1 in materialDuTrus)
                                {

                                    if (dem == 0 && ReqDuTru.USE_TIME != null)
                                    {
                                        item.MATERIAL_DuTru___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Đơn vật tư dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(ReqDuTru.USE_TIME ?? 0), FontStyle.Bold);
                                        item.MATERIAL_DuTru___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);

                                        item.MATERIAL_DuTru_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Đơn vật tư dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(ReqDuTru.USE_TIME ?? 0), FontStyle.Bold);
                                        item.MATERIAL_DuTru_HTU_UNIT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Đơn vật tư dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(ReqDuTru.USE_TIME ?? 0), FontStyle.Bold);
                                        item.MATERIAL_DuTru_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                        item.MATERIAL_DuTru_HTU_UNIT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    }

                                    var left = Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(item1.MATERIAL_TYPE_NAME, FontStyle.Bold);
                                    var amt = (item1.AMOUNT >= 1 && item1.AMOUNT < 10)
                                        ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(item1.AMOUNT)
                                        : Inventec.Common.Number.Convert.NumberToStringRoundMax4(item1.AMOUNT) + "";
                                    var right = amt + " " + item1.SERVICE_UNIT_NAME;

                                    var row = string.Format(
                                        "<table><tr>" +
                                        "<td style=\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0}</td>" +
                                        "<td style=\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{1}</td>" +
                                        "</tr></table>", left, right);
                                    item.MATERIAL_DuTru___DATA += item1.MATERIAL_TYPE_NAME + "  x " + Inventec.Common.Number.Convert.NumberToStringRoundMax4(item1.AMOUNT);
                                    //if (dem < materialDuTrus.Count - 1)
                                    //{
                                    item.MATERIAL_DuTru___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    //}
                                    item.MATERIAL_DuTru_HTU___DATA += item1.MATERIAL_TYPE_NAME + "  x " + Inventec.Common.Number.Convert.NumberToStringRoundMax4(item1.AMOUNT);
                                    item.MATERIAL_DuTru_HTU_UNIT___DATA += row;
                                    if (!string.IsNullOrEmpty(item1.HTU_TEXT))
                                    {
                                        item.MEDICINES_INFUSION_THDT_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                        item.MEDICINES_INFUSION_THDT_HTU___DATA += item1.HTU_TEXT;
                                    }
                                    //if (dem < materialDuTrus.Count - 1)
                                    //{
                                    item.MATERIAL_DuTru_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    item.MATERIAL_DuTru_HTU_UNIT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    //}
                                    dem++;
                                }
                            }
                        }
                    }
                    #endregion

                    #region vật tư thự hiện dự trù
                    item.MATERIAL_THDT___DATA = "";
                    foreach (var ReqTHDT in _ServiceReqTHDT)
                    {
                        if (ReqTHDT.USED_FOR_TRACKING_ID == item.ID && ReqTHDT.IS_NOT_SHOW_MEDICINE_TRACKING == 1)
                        {
                            var materialTHDTs = this._ExpMestMatyReqADOsTHDT != null && this._ExpMestMatyReqADOsTHDT.Count > 0 ? this._ExpMestMatyReqADOsTHDT.Where(o => o.USED_FOR_TRACKING_ID == item.ID && o.TRACKING_ID == item.ID && o.TDL_SERVICE_REQ_ID == ReqTHDT.ID).ToList() : null;


                            if (materialTHDTs != null && materialTHDTs.Count > 0)
                            {
                                int dem = 0;
                                foreach (var item1 in materialTHDTs)
                                {
                                    if (dem == 0 && ReqTHDT.USE_TIME != null)
                                    {
                                        item.MATERIAL_THDT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Thực hiện đơn vật tư dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(ReqTHDT.USE_TIME ?? 0), FontStyle.Bold);
                                        item.MATERIAL_THDT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);

                                        item.MATERIAL_THDT_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Thực hiện đơn vật tư dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(ReqTHDT.USE_TIME ?? 0), FontStyle.Bold);
                                        item.MATERIAL_THDT_HTU_UNIT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Thực hiện đơn vật tư dự trù ngày " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(ReqTHDT.USE_TIME ?? 0), FontStyle.Bold);
                                        item.MATERIAL_THDT_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                        item.MATERIAL_THDT_HTU_UNIT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    }
                                    var left = Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(item1.MATERIAL_TYPE_NAME, FontStyle.Bold);
                                    var amt = (item1.AMOUNT >= 1 && item1.AMOUNT < 10)
                                        ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(item1.AMOUNT)
                                        : Inventec.Common.Number.Convert.NumberToStringRoundMax4(item1.AMOUNT) + "";  
                                    var right = amt + " " + item1.SERVICE_UNIT_NAME;

                                    var row = string.Format(
                                        "<table><tr>" +
                                        "<td style=\"vertical-align: top\" width=\"650\" text-align=\"left\" align=\"left\">{0}</td>" +
                                        "<td style=\"vertical-align: top\" text-align=\"right\" align=\"right\" width=\"150\">{1}</td>" +
                                        "</tr></table>", left, right);
                                    item.MATERIAL_THDT___DATA += item1.MATERIAL_TYPE_NAME + "  x " + Inventec.Common.Number.Convert.NumberToStringRoundMax4(item1.AMOUNT);
                                    //if (dem < materialTHDTs.Count - 1)
                                    //{
                                    item.MATERIAL_THDT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    //}



                                    item.MATERIAL_THDT_HTU___DATA += item1.MATERIAL_TYPE_NAME + "  x " + Inventec.Common.Number.Convert.NumberToStringRoundMax4(item1.AMOUNT);
                                    item.MATERIAL_THDT_HTU_UNIT___DATA += row;
                                    if (!string.IsNullOrEmpty(item1.HTU_TEXT))
                                    {
                                        item.MATERIAL_THDT_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                        item.MATERIAL_THDT_HTU_UNIT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                        item.MATERIAL_THDT_HTU___DATA += item1.HTU_TEXT;
                                        item.MATERIAL_THDT_HTU_UNIT___DATA += item1.HTU_TEXT;
                                    }
                                    //if (dem < materialTHDTs.Count - 1)
                                    //{
                                    item.MATERIAL_THDT_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    item.MATERIAL_THDT_HTU_UNIT___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    //}
                                    dem++;
                                }
                            }
                        }
                    }
                    #endregion

                    item.IMP_MEST_MEDICINE___DATA = "";
                    var impMestMedicineADOs = this._ImpMestMedicineADOs != null && this._ImpMestMedicineADOs.Count > 0 ? this._ImpMestMedicineADOs.Where(o => o.TRACKING_ID == item.ID).ToList() : null;
                    if (impMestMedicineADOs != null && impMestMedicineADOs.Count > 0)
                    {
                        int dem = 0;
                        foreach (var item1 in impMestMedicineADOs)
                        {
                            item.IMP_MEST_MEDICINE___DATA += item1.MEDICINE_TYPE_NAME + " " + Inventec.Common.Number.Convert.NumberToStringRoundMax4(item1.AMOUNT);
                            if (dem < impMestMedicineADOs.Count - 1)
                            {
                                item.IMP_MEST_MEDICINE___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                            }
                            dem++;
                        }
                    }
                    item.IMP_MEST_MEDICINE_ACIN___DATA = "";

                    var impMestMedicineAcinADOs = this._ImpMestMedicineADOs != null && this._ImpMestMedicineADOs.Count > 0 ? this._ImpMestMedicineADOs.Where(o => o.TRACKING_ID == item.ID).ToList() : null;
                    if (impMestMedicineAcinADOs != null && impMestMedicineAcinADOs.Count > 0)
                    {
                        int dem = 0;
                        foreach (var item1 in impMestMedicineAcinADOs)
                        {
                            var nameAcin = item1.MEDICINE_TYPE_NAME;
                            if (!string.IsNullOrEmpty(item1.ACTIVE_INGR_BHYT_NAME))
                            {
                                nameAcin += " (" + item1.ACTIVE_INGR_BHYT_NAME + ")";
                            }
                            item.IMP_MEST_MEDICINE_ACIN___DATA += nameAcin + " " + Inventec.Common.Number.Convert.NumberToStringRoundMax4(item1.AMOUNT);
                            if (dem < impMestMedicineAcinADOs.Count - 1)
                            {
                                item.IMP_MEST_MEDICINE_ACIN___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                            }
                            dem++;
                        }
                    }

                    item.IMP_MEST_MATERIAL___DATA = "";
                    var impMestMaterialADOs = this._ImpMestMaterialADOs != null && this._ImpMestMaterialADOs.Count > 0 ? this._ImpMestMaterialADOs.Where(o => o.TRACKING_ID == item.ID).ToList() : null;
                    if (impMestMaterialADOs != null && impMestMaterialADOs.Count > 0)
                    {
                        int dem = 0;
                        foreach (var item1 in impMestMaterialADOs)
                        {
                            item.IMP_MEST_MATERIAL___DATA += item1.MATERIAL_TYPE_NAME + " " + Inventec.Common.Number.Convert.NumberToStringRoundMax4(item1.AMOUNT);
                            if (dem < impMestMaterialADOs.Count - 1)
                            {
                                item.IMP_MEST_MATERIAL___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                            }
                            dem++;
                        }
                    }
                    item.TT_SERVICE___DATA = "";
                    var ttServices = this._TTServices != null && this._TTServices.Count > 0 ? this._TTServices.Where(o => o.TRACKING_ID == item.ID).ToList() : null;
                    if (ttServices != null && ttServices.Count > 0)
                    {
                        int dem = 0;
                        foreach (var item1 in ttServices)
                        {
                            item.TT_SERVICE___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(item1.TDL_SERVICE_NAME, FontStyle.Bold) + "    -     " + item1.INSTRUCTION_NOTE;
                            if (dem < ttServices.Count - 1)
                            {
                                item.TT_SERVICE___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                            }
                            lstServiceCls.Add(new ServiceCLS() { SERVICE_TYPE_NAME = item1.SERVICE_TYPE_NAME, SERVICE_NAME = item1.TDL_SERVICE_NAME, AMOUNT = item1.AMOUNT, INSTRUCTION_NOTE = item1.INSTRUCTION_NOTE, NUM_ORDER_SERVICE_TYPE = item1.NUM_ORDER_SERVICE_TYPE ?? Int64.MinValue, IsGoupService = item1.IsGoupService, USE_TIME = item1.USE_TIME, TDL_INTRUCTION_TIME = item1.TDL_INTRUCTION_TIME, TDL_SERVICE_UNIT_ID = item1.TDL_SERVICE_UNIT_ID, SERVICE_ID = item1.SERVICE_ID, serviceSplits = item1.serviceSplits, TDL_SERVICE_TYPE_ID = item1.TDL_SERVICE_TYPE_ID });
                            dem++;
                        }
                    }

                    item.SERVICE_CLS___DATA = "";
                    item.SERVICE_CLS_BOLD___DATA = "";
                    item.SERVICE_CLS_X01___DATA = "";
                    item.SERVICE_CLS_BOLD_X01___DATA = "";
                    var listServiceCLSs = this._ServiceCLSs != null && this._ServiceCLSs.Count > 0 ? this._ServiceCLSs.Where(o => o.TRACKING_ID == item.ID).ToList() : null;
                    if (listServiceCLSs != null && listServiceCLSs.Count > 0 && !string.IsNullOrEmpty(listServiceCLSs[0].SERVICE_NAME))
                    {
                        int dem = 0;
                        if (listServiceCLSs.Select(o => o.TDL_INTRUCTION_DATE).Distinct().Count() == 1)
                        {
                            foreach (var item1 in listServiceCLSs)
                            {
                                item.SERVICE_CLS___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(item1.SERVICE_TYPE_NAME, FontStyle.Bold) + "  " + item1.SERVICE_NAME;
                                item.SERVICE_CLS_X01___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(item1.SERVICE_TYPE_NAME, FontStyle.Bold) + "  " + item1.SERVICE_NAME;
                                item.SERVICE_CLS_BOLD___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(item1.SERVICE_TYPE_NAME, FontStyle.Bold) + "  " + Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(item1.SERVICE_NAME, FontStyle.Bold);
                                item.SERVICE_CLS_BOLD_X01___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(item1.SERVICE_TYPE_NAME, FontStyle.Bold) + "  " + Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(item1.SERVICE_NAME, FontStyle.Bold);
                                if (item1.AMOUNT > 0)
                                {
                                    item.SERVICE_CLS___DATA += "           x" + item1.AMOUNT;
                                    item.SERVICE_CLS_BOLD___DATA += "           x" + item1.AMOUNT;

                                    var amount = ((item1.AMOUNT >= 1 && item1.AMOUNT < 10) ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(item1.AMOUNT) : Inventec.Common.Number.Convert.NumberToStringRoundMax4(item1.AMOUNT) + "");
                                    item.SERVICE_CLS_X01___DATA += "           x" + amount;
                                    item.SERVICE_CLS_BOLD_X01___DATA += "           x" + amount;
                                }

                                if (dem < listServiceCLSs.Count - 1)
                                {
                                    item.SERVICE_CLS___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    item.SERVICE_CLS_X01___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    item.SERVICE_CLS_BOLD___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    item.SERVICE_CLS_BOLD_X01___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                }
                                lstServiceCls.Add(new ServiceCLS() { SERVICE_TYPE_NAME = item1.SERVICE_TYPE_NAME, SERVICE_NAME = item1.SERVICE_NAME, AMOUNT = item1.AMOUNT, INSTRUCTION_NOTE = item1.INSTRUCTION_NOTE, NUM_ORDER_SERVICE_TYPE = item1.NUM_ORDER_SERVICE_TYPE ?? Int64.MinValue, IsGoupService = item1.IsGoupService, USE_TIME = item1.USE_TIME, TDL_INTRUCTION_TIME = item1.TDL_INTRUCTION_TIME, TDL_SERVICE_UNIT_ID = item1.TDL_SERVICE_UNIT_ID, SERVICE_ID = item1.SERVICE_ID, serviceSplits = item1.serviceSplits, TDL_SERVICE_TYPE_ID = item1.TDL_SERVICE_TYPE_ID });
                                dem++;
                            }
                        }
                        else
                        {
                            foreach (var item1 in listServiceCLSs)
                            {
                                if (item1.INTRUCTION_DATE_STR > 0)
                                {
                                    item.SERVICE_CLS___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Ngày y lệnh: " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(item1.INTRUCTION_DATE_STR), FontStyle.Bold) + Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    item.SERVICE_CLS_X01___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Ngày y lệnh: " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(item1.INTRUCTION_DATE_STR), FontStyle.Bold) + Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    item.SERVICE_CLS_BOLD___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Ngày y lệnh: " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(item1.INTRUCTION_DATE_STR), FontStyle.Bold) + Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    item.SERVICE_CLS_BOLD_X01___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("Ngày y lệnh: " + Inventec.Common.DateTime.Convert.TimeNumberToDateString(item1.INTRUCTION_DATE_STR), FontStyle.Bold) + Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                }

                                item.SERVICE_CLS___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(item1.SERVICE_TYPE_NAME, FontStyle.Bold) + "  " + item1.SERVICE_NAME;
                                item.SERVICE_CLS_X01___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(item1.SERVICE_TYPE_NAME, FontStyle.Bold) + "  " + item1.SERVICE_NAME;
                                item.SERVICE_CLS_BOLD___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(item1.SERVICE_TYPE_NAME, FontStyle.Bold) + "  " + Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(item1.SERVICE_NAME, FontStyle.Bold);
                                item.SERVICE_CLS_BOLD_X01___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(item1.SERVICE_TYPE_NAME, FontStyle.Bold) + "  " + Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(item1.SERVICE_NAME, FontStyle.Bold);

                                if (item1.AMOUNT > 0)
                                {
                                    item.SERVICE_CLS___DATA += "           x" + item1.AMOUNT;
                                    item.SERVICE_CLS_BOLD___DATA += "           x" + item1.AMOUNT;

                                    var amount = ((item1.AMOUNT >= 1 && item1.AMOUNT < 10) ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(item1.AMOUNT) : Inventec.Common.Number.Convert.NumberToStringRoundMax4(item1.AMOUNT) + "");
                                    item.SERVICE_CLS_X01___DATA += "           x" + amount;
                                    item.SERVICE_CLS_BOLD_X01___DATA += "           x" + amount;
                                }

                                if (dem < listServiceCLSs.Count - 1)
                                {
                                    item.SERVICE_CLS___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    item.SERVICE_CLS_X01___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    item.SERVICE_CLS_BOLD___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    item.SERVICE_CLS_BOLD_X01___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                }
                                lstServiceCls.Add(new ServiceCLS() { SERVICE_TYPE_NAME = item1.SERVICE_TYPE_NAME, SERVICE_NAME = item1.SERVICE_NAME, AMOUNT = item1.AMOUNT, INSTRUCTION_NOTE = item1.INSTRUCTION_NOTE, NUM_ORDER_SERVICE_TYPE = item1.NUM_ORDER_SERVICE_TYPE ?? Int64.MinValue, IsGoupService = item1.IsGoupService, USE_TIME = item1.USE_TIME, TDL_INTRUCTION_TIME = item1.TDL_INTRUCTION_TIME, TDL_SERVICE_UNIT_ID = item1.TDL_SERVICE_UNIT_ID, SERVICE_ID = item1.SERVICE_ID, serviceSplits = item1.serviceSplits, TDL_SERVICE_TYPE_ID = item1.TDL_SERVICE_TYPE_ID });
                                dem++;
                            }
                        }


                    }
                    var serviceReqDSAs = (ServiceReq != null && ServiceReq.Count > 0) ?
                    ServiceReq
                    : null;
                    LogSystem.Info("serviceReqDSAs: " + LogUtil.TraceData("serviceReqDSAs: ", serviceReqDSAs));
                    if (rdo._SereServRations != null && rdo._SereServRations.Count > 0)
                    {
                        var groupedRations = rdo._SereServRations
                            .GroupBy(o => o.TRACKING_ID)
                            .Select(g => g.ToList())
                            .ToList();
                        foreach (var rationGroup in groupedRations)
                        {
                            SereServRationADO ado = new SereServRationADO(rationGroup[0]);

                            List<string> completedList = new List<string>();
                            List<string> uncompletedList = new List<string>();

                            foreach (var ration in rationGroup.OrderBy(o => o.RATION_TIME_ID))
                            {
                                var rationService = serviceReqDSAs.FirstOrDefault(s => s.ID == ration.SERVICE_REQ_ID);
                                if (rationService == null)
                                    continue;

                                string info = ration.RATION_TIME_NAME + ": " + ration.SERVICE_CODE + " - " + ration.SERVICE_NAME;

                                if (rationService.SERVICE_REQ_STT_ID == IMSys.DbConfig.HIS_RS.HIS_SERVICE_REQ_STT.ID__HT)
                                    completedList.Add(info);
                                else
                                    uncompletedList.Add(info);
                            }

                            string completedText = completedList.Count > 0 ? string.Join("; ", completedList) : "";
                            string uncompletedText = uncompletedList.Count > 0 ? string.Join("; ", uncompletedList) : "";

                            string finalText = "";

                            if (!string.IsNullOrEmpty(completedText))
                                finalText += completedText;

                            if (!string.IsNullOrEmpty(uncompletedText))
                            {
                                if (finalText != "")
                                {
                                    finalText += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                }    
                                finalText += uncompletedText;
                                finalText += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                            }

                            item.SERVICE_RATION___DATA = finalText; 
                        }
                    }



                    //CARE
                    var listCares = this.rdo._Cares != null && this.rdo._Cares.Count > 0 ? this.rdo._Cares.Where(o => o.TRACKING_ID == item.ID).ToList() : null;
                    if (listCares != null && listCares.Count > 0)
                    {
                        int dem = 0;
                        item.CARE___DATA = "";
                        foreach (var item1 in listCares)
                        {
                            item.CARE___DATA += String.Format("{0}", item1.NUTRITION);
                            if (dem < listCares.Count - 1)
                            {
                                item.CARE___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                            }
                            dem++;
                        }
                    }

                    //CareDetail
                    var listCareDetails = this.rdo._CareDetails != null && this.rdo._CareDetails.Count > 0 ? this.rdo._CareDetails.Where(o => o.TRACKING_ID == item.ID).ToList() : null;
                    if (listCareDetails != null && listCareDetails.Count > 0)
                    {
                        int dem = 0;
                        item.CARE_DETAIL___DATA = "";
                        foreach (var item1 in listCareDetails)
                        {
                            item.CARE_DETAIL___DATA += String.Format("{0}", item1.CARE_TYPE_NAME);
                            if (dem < listCareDetails.Count - 1)
                            {
                                item.CARE_DETAIL___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                            }
                            dem++;
                        }
                    }

                    ///Xử lý danh sách tổng hợp
                    if (rdo._WorkPlaceSDO.IsOrderByType == 2)
                    {
                        List<ExpMestMetyReqADO> _dataNews1 = new List<ExpMestMetyReqADO>();
                        var itemOrder = lstExpMestMety.OrderByDescending(p => p.MEDICINE_GROUP_NUM_ORDER).ToList();
                        var dataGroups = itemOrder.GroupBy(p => p.MEDICINE_GROUP_NUM_ORDER).Select(p => p.ToList()).ToList();
                        foreach (var itemGr in dataGroups)
                        {
                            var dtGroups = itemGr.OrderByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();
                            _dataNews1.AddRange(dtGroups);
                        }
                        lstExpMestMety = _dataNews1;
                    }
                    else if (rdo._WorkPlaceSDO.IsOrderByType == 1)
                    {
                        lstExpMestMety = (lstExpMestMety.OrderByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList());
                    }
                    else if (rdo._WorkPlaceSDO.IsOrderByType == 0)
                    {
                        lstExpMestMety = (lstExpMestMety.OrderBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(q => q.ID).ThenBy(p => p.NUMBER_H_N).ThenBy(n => n.USING_COUNT_NUMBER).ToList());

                    }
                    else if (rdo._WorkPlaceSDO.IsOrderByType == 3)
                    {
                        lstExpMestMety = (lstExpMestMety.OrderBy(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList());
                    }
                    else if (rdo._WorkPlaceSDO.IsOrderByType == 4)
                    {
                        lstExpMestMety = ProcessSortListExpMestMetyReq(lstExpMestMety);
                        var groupByMedicineLine = lstExpMestMety.GroupBy(o => new { o.MEDICINE_LINE_ID, o.MEDICINE_LINE_NAME }).ToList();
                        item.MEDICINES_MERGE_DETAIL___DATA = "";
                        item.MEDICINES_MERGE_DETAIL_HTU___DATA = "";
                        foreach (var ml in groupByMedicineLine)
                        {

                            Inventec.Common.Logging.LogSystem.Debug(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => ml.Key.MEDICINE_LINE_NAME), ml.Key.MEDICINE_LINE_NAME));
                            item.MEDICINES_MERGE_DETAIL___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("- " + ml.Key.MEDICINE_LINE_NAME, FontStyle.Bold);
                            item.MEDICINES_MERGE_DETAIL___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                            item.MEDICINES_MERGE_DAY___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("- " + ml.Key.MEDICINE_LINE_NAME, FontStyle.Bold);
                            item.MEDICINES_MERGE_DAY___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                            item.MEDICINES_MERGE_DETAIL_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("- " + ml.Key.MEDICINE_LINE_NAME, FontStyle.Bold);
                            item.MEDICINES_MERGE_DETAIL_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                            item.MEDICINES_MERGE_DAY_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("- " + ml.Key.MEDICINE_LINE_NAME, FontStyle.Bold);
                            item.MEDICINES_MERGE_DAY_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                            item.MEDICINES_MERGE_DAY_HTU_FULL___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("- " + ml.Key.MEDICINE_LINE_NAME, FontStyle.Bold);
                            item.MEDICINES_MERGE_DAY_HTU_FULL___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                            var groupByRemedy = ml.GroupBy(o => o.TDL_SERVICE_REQ_ID).ToList();
                            foreach (var re in groupByRemedy)
                            {
                                var uiTime = re.ToList()[0].USE_TIME ?? re.ToList()[0].INTRUCTION_TIME;
                                if (re.ToList()[0].REMEDY_COUNT != null)
                                {
                                    re.ToList()[0].ASSIGN_TIME_TO = (re.ToList()[0].ASSIGN_TIME_TO ?? 0) < uiTime ? uiTime : re.ToList()[0].ASSIGN_TIME_TO;
                                    item.MEDICINES_MERGE_DETAIL___DATA += string.Format("Bài thuốc sử dụng từ ngày {0} đến ngày {1}", Inventec.Common.DateTime.Convert.TimeNumberToDateString(uiTime), Inventec.Common.DateTime.Convert.TimeNumberToDateString(re.ToList()[0].ASSIGN_TIME_TO ?? uiTime));
                                    item.MEDICINES_MERGE_DETAIL___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);

                                    item.MEDICINES_MERGE_DETAIL_HTU___DATA += string.Format("Bài thuốc sử dụng từ ngày {0} đến ngày {1}", Inventec.Common.DateTime.Convert.TimeNumberToDateString(uiTime), Inventec.Common.DateTime.Convert.TimeNumberToDateString(re.ToList()[0].ASSIGN_TIME_TO ?? uiTime));
                                    item.MEDICINES_MERGE_DETAIL_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                }
                                item.MEDICINES_MERGE_DETAIL___DATA += string.Join("", re.ToList().Select(o => o.DATA_REPX));
                                //item.MEDICINES_MERGE_DETAIL___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);

                                item.MEDICINES_MERGE_DETAIL_HTU___DATA += string.Join("", re.ToList().Select(o => o.DATA_REPX));

                                if (re.ToList()[0].REMEDY_COUNT != null)
                                {
                                    long userTimeTo = re.ToList().Max(p => p.USE_TIME_TO ?? 0);
                                    long assignTimeTo = re.ToList()[0].ASSIGN_TIME_TO ?? 0;
                                    long intructionTime = uiTime;

                                    if (userTimeTo > 0 && intructionTime > 0)
                                    {
                                        DateTime dtIntructionTime = System.DateTime.ParseExact(intructionTime.ToString(), "yyyyMMddHHmmss",
                                              System.Globalization.CultureInfo.InvariantCulture);
                                        DateTime dtUserTimeTo = System.DateTime.ParseExact(userTimeTo.ToString(), "yyyyMMddHHmmss",
                                                               System.Globalization.CultureInfo.InvariantCulture);
                                        TimeSpan ts = new TimeSpan();
                                        ts = (TimeSpan)(dtUserTimeTo - dtIntructionTime);
                                        if (ts != null && ts.Days >= 0)
                                        {
                                            re.ToList()[0].DAY_COUNT = ts.Days + 1;
                                        }
                                    }

                                    if (assignTimeTo > 0 && intructionTime > 0)
                                    {
                                        DateTime dtIntructionTime = Inventec.Common.DateTime.Convert.TimeNumberToSystemDateTime(Int64.Parse(intructionTime.ToString().Substring(0, 8) + "000000")) ?? DateTime.Now;
                                        DateTime dtassignTimeTo = Inventec.Common.DateTime.Convert.TimeNumberToSystemDateTime(Int64.Parse(assignTimeTo.ToString().Substring(0, 8) + "000000")) ?? DateTime.Now;
                                        TimeSpan ts = new TimeSpan();
                                        ts = (TimeSpan)(dtassignTimeTo - dtIntructionTime);
                                        if (ts != null && ts.Days >= 0)
                                        {
                                            item.MEDICINES_MERGE_DETAIL___DATA += string.Format("x {0} thang", re.ToList()[0].DAY_COUNT * re.ToList()[0].REMEDY_COUNT * (ts.Days + 1));
                                            item.MEDICINES_MERGE_DETAIL___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);

                                            item.MEDICINES_MERGE_DETAIL_HTU___DATA += string.Format("x {0} thang", re.ToList()[0].DAY_COUNT * re.ToList()[0].REMEDY_COUNT * (ts.Days + 1));
                                            item.MEDICINES_MERGE_DETAIL_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                        }
                                    }
                                }
                                if (rdo._DicServiceReqs != null && rdo._DicServiceReqs.Count > 0 && rdo._DicServiceReqs.ContainsKey(re.Key ?? 0) && !string.IsNullOrEmpty(rdo._DicServiceReqs[re.Key ?? 0].ADVISE))
                                {
                                    item.MEDICINES_MERGE_DETAIL___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(" " + rdo._DicServiceReqs[re.Key ?? 0].ADVISE, FontStyle.Italic);
                                    item.MEDICINES_MERGE_DETAIL___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                }

                                if (!string.IsNullOrEmpty(re.ToList()[0].HTU_TEXT))
                                {
                                    item.MEDICINES_MERGE_DETAIL_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(" " + re.ToList()[0].HTU_TEXT, FontStyle.Italic);
                                    item.MEDICINES_MERGE_DETAIL_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                }


                            }


                            var SortIntructionTime = ml.ToList()
                                .OrderBy(o => o.INTRUCTION_TIME)
                                .GroupBy(o => new { o.USE_TIME, o.INTRUCTION_TIME, o.MEDICINE_TYPE_CODE, o.TDL_SERVICE_REQ_ID })
                                .Select(g => g.First())
                                .ToList();

                            ProcessAddKeyMergeDay(SortIntructionTime.ToList(), item);

                        }
                    }

                    if (rdo._WorkPlaceSDO.IsOrderByType < 4)
                    {
                        item.MEDICINES_MERGE_DETAIL___DATA = string.Join(Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br), lstExpMestMety.Select(o => o.DATA_REPX));
                        item.MEDICINES_MERGE_DETAIL_HTU___DATA = string.Join(Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br), lstExpMestMety.Select(o => o.DATA_REPX));
                        item.MEDICINES_MERGE_DAY___DATA = string.Join(Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br), lstExpMestMety.Select(o => o.DATA_DAY_REPX));
                        item.MEDICINES_MERGE_DAY_HTU___DATA = string.Join(Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br), lstExpMestMety.Select(o => o.DATA_DAY_HTU_REPX));
                        item.MEDICINES_MERGE_DAY_HTU_FULL___DATA = string.Join(Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br), lstExpMestMety.Select(o => o.DATA_DAY_HTU_FULL_REPX));
                    }

                    item.SERVICE_MERGE_X01___DATA = "";
                    item.SERVICE_MERGE_X01___DATA1 = "";
                    if (lstServiceCls != null && lstServiceCls.Count > 0)
                    {
                        lstServiceCls.ForEach(o =>
                        {
                            o.SERVICE_TYPE_NAME = (o.SERVICE_TYPE_NAME ?? "").Replace(":", "").Trim();//Xóa bỏ dấu : sau loại dịch vụ nếu có
                        });
                        var groupServiceType = lstServiceCls.Where(o => o.NUM_ORDER_SERVICE_TYPE > 0).GroupBy(o => new { o.NUM_ORDER_SERVICE_TYPE, o.TDL_SERVICE_TYPE_ID }).ToList().OrderByDescending(o => o.Key.NUM_ORDER_SERVICE_TYPE).ToList();
                        var ListNumOrderNull = lstServiceCls.Where(o => o.NUM_ORDER_SERVICE_TYPE < 0).ToList();
                        if (ListNumOrderNull != null && ListNumOrderNull.Count > 0)
                        {
                            var groupNomOrderNull = ListNumOrderNull.OrderBy(o => o.USE_TIME ?? Int64.MinValue).OrderBy(o => o.TDL_INTRUCTION_TIME).GroupBy(o => new { o.NUM_ORDER_SERVICE_TYPE, o.TDL_SERVICE_TYPE_ID }).ToList();
                            if (groupServiceType == null)
                                groupServiceType = groupNomOrderNull;
                            else
                                groupServiceType.AddRange(groupNomOrderNull);
                        }
                        foreach (var st in groupServiceType)
                        {
                            item.SERVICE_MERGE_X01___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("- " + (!string.IsNullOrEmpty(st.ToList()[0].SERVICE_TYPE_NAME) ? st.ToList()[0].SERVICE_TYPE_NAME : rdo._ServiceTypes.FirstOrDefault(o => o.ID == st.Key.TDL_SERVICE_TYPE_ID).SERVICE_TYPE_NAME) + ":", FontStyle.Bold);
                            item.SERVICE_MERGE_X01___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                            item.SERVICE_MERGE_X01___DATA1 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle("- " + (!string.IsNullOrEmpty(st.ToList()[0].SERVICE_TYPE_NAME) ? st.ToList()[0].SERVICE_TYPE_NAME : rdo._ServiceTypes.FirstOrDefault(o => o.ID == st.Key.TDL_SERVICE_TYPE_ID).SERVICE_TYPE_NAME) + ":", FontStyle.Bold);
                            item.SERVICE_MERGE_X01___DATA1 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                            List<ServiceCLS> serCls = new List<ServiceCLS>();
                            foreach (var sv in st)
                            {
                                if (sv.IsGoupService)
                                {
                                    serCls.AddRange(sv.serviceSplits);
                                }
                                else
                                {
                                    serCls.Add(sv);
                                }
                            }
                            serCls = serCls.OrderBy(o => o.USE_TIME ?? Int64.MinValue).ThenBy(o => o.TDL_INTRUCTION_TIME).ToList();
                            foreach (var slc in serCls)
                            {
                                if (slc.SERVICE_ID > 0)
                                {
                                    slc.SERVICE_PARENT_ID = BackendDataWorker.Get<V_HIS_SERVICE>().FirstOrDefault(o => o.ID == slc.SERVICE_ID).PARENT_ID;
                                    if (slc.SERVICE_PARENT_ID != null)
                                    {
                                        var parentS = BackendDataWorker.Get<V_HIS_SERVICE>().FirstOrDefault(o => o.ID == slc.SERVICE_PARENT_ID);
                                        slc.SERVICE_NUM_ORDER = parentS != null && parentS.NUM_ORDER != null ? (long?)parentS.NUM_ORDER : null;
                                    }
                                }
                            }
                            var groupByServiceParent = serCls.GroupBy(o => new { o.SERVICE_PARENT_ID, o.SERVICE_NUM_ORDER }).OrderBy(o => o.Key.SERVICE_NUM_ORDER ?? -1).ThenBy(o => o.Key.SERVICE_PARENT_ID ?? -1).ToList();
                            foreach (var serClsByParent in groupByServiceParent)
                            {
                                var groupService = serClsByParent.OrderBy(o => o.USE_TIME ?? Int64.MinValue).ThenBy(o => o.TDL_INTRUCTION_TIME).GroupBy(o => o.SERVICE_ID).ToList();

                                foreach (var gs in groupService)
                                {
                                    var sv = gs.ToList()[0];
                                    var amount = gs.ToList().Sum(o => o.AMOUNT);
                                    var instructionNotes = gs.ToList().Where(o => !string.IsNullOrEmpty(o.INSTRUCTION_NOTE)).ToList();
                                    var strInstructionNote = "";
                                    if (instructionNotes != null && instructionNotes.Count > 0)
                                    {
                                        strInstructionNote = string.Join(", ", instructionNotes.Select(o => o.INSTRUCTION_NOTE));
                                    }
                                    if (!string.IsNullOrEmpty(strInstructionNote))
                                    {
                                        item.SERVICE_MERGE_X01___DATA += sv.SERVICE_NAME.Replace(":", "").Trim() + ": " + Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(strInstructionNote, FontStyle.Italic);
                                        item.SERVICE_MERGE_X01___DATA1 += sv.SERVICE_NAME.Replace(":", "").Trim() + ": " + Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(strInstructionNote, FontStyle.Italic);
                                    }
                                    else
                                    {
                                        item.SERVICE_MERGE_X01___DATA += sv.SERVICE_NAME.Replace(";", "").Trim();
                                        item.SERVICE_MERGE_X01___DATA1 += sv.SERVICE_NAME.Replace(";", "").Trim();
                                    }
                                    if (rdo._ServiceTypes.FirstOrDefault(o => o.ID == st.Key.TDL_SERVICE_TYPE_ID).ID != IMSys.DbConfig.HIS_RS.HIS_SERVICE_TYPE.ID__TT)
                                    {
                                        var strAmount = ((amount >= 1 && amount < 10) ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount) : Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount) + "");
                                        item.SERVICE_MERGE_X01___DATA += " x" + strAmount;
                                        var serviceUnit = HIS.Desktop.LocalStorage.BackendData.BackendDataWorker.Get<HIS_SERVICE_UNIT>().FirstOrDefault(o => o.ID == sv.TDL_SERVICE_UNIT_ID);
                                        if (serviceUnit != null)
                                            item.SERVICE_MERGE_X01___DATA += " " + serviceUnit.SERVICE_UNIT_NAME;
                                    }

                                    var strAmountDT1 = ((amount >= 1 && amount < 10) ? "0" + Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount) : Inventec.Common.Number.Convert.NumberToStringRoundMax4(amount) + "");
                                    item.SERVICE_MERGE_X01___DATA1 += " x" + strAmountDT1;
                                    var serviceUnitDT1 = HIS.Desktop.LocalStorage.BackendData.BackendDataWorker.Get<HIS_SERVICE_UNIT>().FirstOrDefault(o => o.ID == sv.TDL_SERVICE_UNIT_ID);
                                    if (serviceUnitDT1 != null)
                                        item.SERVICE_MERGE_X01___DATA1 += " " + serviceUnitDT1.SERVICE_UNIT_NAME;
                                    item.SERVICE_MERGE_X01___DATA1 += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                                    item.SERVICE_MERGE_X01___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);

                                }
                            }
                        }
                    }

                    var user = users != null ? users.FirstOrDefault(o => o.LOGINNAME == item.CREATOR) : null;
                    item.TRACKING_USERNAME = user != null ? user.USERNAME : "";

                    item.ICD_DIFF_CODE = GetStringValueInSingleValueDictionaryByKey("ICD_DIFF_CODE");
                    item.ICD_DIFF_TEXT = GetStringValueInSingleValueDictionaryByKey("ICD_DIFF_TEXT");
                    item.PARENT_ORGANIZATION_NAME = GetStringValueInSingleValueDictionaryByKey(Mps000062ExtendSingleKey.PARENT_ORGANIZATION_NAME);
                    item.ORGANIZATION_NAME = GetStringValueInSingleValueDictionaryByKey(Mps000062ExtendSingleKey.ORGANIZATION_NAME);
                    item.DEPARTMENT_NAME = GetStringValueInSingleValueDictionaryByKey(Mps000062ExtendSingleKey.DEPARTMENT_NAME);

                    item.EXECUTE_TIME_DHST = GetStringValueInSingleValueDictionaryByKey(Mps000062ExtendSingleKey.EXECUTE_TIME_DHST);
                    item.NGAY_1 = GetStringValueInSingleValueDictionaryByKey(Mps000062ExtendSingleKey.NGAY_1);
                    item.NGAY_2 = GetStringValueInSingleValueDictionaryByKey(Mps000062ExtendSingleKey.NGAY_2);
                    item.NGAY_3 = GetStringValueInSingleValueDictionaryByKey(Mps000062ExtendSingleKey.NGAY_3);
                    item.NGAY_4 = GetStringValueInSingleValueDictionaryByKey(Mps000062ExtendSingleKey.NGAY_4);
                    item.Y_LENH_1 = GetStringValueInSingleValueDictionaryByKey(Mps000062ExtendSingleKey.Y_LENH_1);
                    item.Y_LENH_2 = GetStringValueInSingleValueDictionaryByKey(Mps000062ExtendSingleKey.Y_LENH_2);
                    item.Y_LENH_3 = GetStringValueInSingleValueDictionaryByKey(Mps000062ExtendSingleKey.Y_LENH_3);
                    item.Y_LENH_4 = GetStringValueInSingleValueDictionaryByKey(Mps000062ExtendSingleKey.Y_LENH_4);
                    item.TDL_PATIENT_NAME = GetStringValueInSingleValueDictionaryByKey("TDL_PATIENT_NAME");
                    item.AGE = GetStringValueInSingleValueDictionaryByKey(Mps000062ExtendSingleKey.AGE);
                    item.AGE_TRACKING = GetStringValueInSingleValueDictionaryByKey(Mps000062ExtendSingleKey.AGE_TRACKING);
                    item.TDL_PATIENT_GENDER_NAME = GetStringValueInSingleValueDictionaryByKey("TDL_PATIENT_GENDER_NAME");
                    item.TDL_PATIENT_ADDRESS = GetStringValueInSingleValueDictionaryByKey("TDL_PATIENT_ADDRESS");
                    item.IN_CODE = GetStringValueInSingleValueDictionaryByKey("IN_CODE");
                    item.PHONE = GetStringValueInSingleValueDictionaryByKey(Mps000062ExtendSingleKey.PHONE);
                    item.ROOM_NAME = GetStringValueInSingleValueDictionaryByKey(Mps000062ExtendSingleKey.ROOM_NAME);
                    item.BED_NAME = GetStringValueInSingleValueDictionaryByKey("BED_NAME");
                    item.ICD_NAME_FULL = GetStringValueInSingleValueDictionaryByKey("ICD_NAME");
                    item.TREATMENT_CODE = GetStringValueInSingleValueDictionaryByKey(Mps000062ExtendSingleKey.TREATMENT_CODE);
                    item.TDL_PATIENT_CODE = GetStringValueInSingleValueDictionaryByKey("TDL_PATIENT_CODE");
                    item.ICD_CODE_BY_TRACKING = GetStringValueInSingleValueDictionaryByKey("ICD_CODE_BY_TRACKING");
                    item.ICD_NAME_BY_TRACKING = GetStringValueInSingleValueDictionaryByKey("ICD_NAME_BY_TRACKING");
                    item.ICD_SUB_CODE_BY_TRACKING = GetStringValueInSingleValueDictionaryByKey("ICD_SUB_CODE_BY_TRACKING");
                    item.ICD_TEXT_BY_TRACKING = GetStringValueInSingleValueDictionaryByKey("ICD_TEXT_BY_TRACKING");

                    item.ADVISE = GetStringValueInSingleValueDictionaryByKey("ADVISE");
                    item.APPOINTMENT_CODE = GetStringValueInSingleValueDictionaryByKey("APPOINTMENT_CODE");
                    item.APPOINTMENT_DESC = GetStringValueInSingleValueDictionaryByKey("APPOINTMENT_DESC");
                    item.APPOINTMENT_EXAM_ROOM_IDS = GetStringValueInSingleValueDictionaryByKey("APPOINTMENT_EXAM_ROOM_IDS");
                    item.APPOINTMENT_SURGERY = GetStringValueInSingleValueDictionaryByKey("APPOINTMENT_SURGERY");
                    item.APPOINTMENT_TIME = Inventec.Common.TypeConvert.Parse.ToInt64(GetStringValueInSingleValueDictionaryByKey("APPOINTMENT_TIME"));
                    item.AUTO_DISCOUNT_RATIO = Inventec.Common.TypeConvert.Parse.ToDecimal(GetStringValueInSingleValueDictionaryByKey("AUTO_DISCOUNT_RATIO"));
                    item.BRANCH_ID = Inventec.Common.TypeConvert.Parse.ToInt64(GetStringValueInSingleValueDictionaryByKey("BRANCH_ID"));
                    item.CLINICAL_IN_TIME = Inventec.Common.TypeConvert.Parse.ToInt64(GetStringValueInSingleValueDictionaryByKey("CLINICAL_IN_TIME"));
                    item.DEATH_TIME = Inventec.Common.TypeConvert.Parse.ToInt64(GetStringValueInSingleValueDictionaryByKey("DEATH_TIME"));
                    item.DEATH_WITHIN_ID = Inventec.Common.TypeConvert.Parse.ToInt64(GetStringValueInSingleValueDictionaryByKey("DEATH_WITHIN_ID"));
                    item.EMERGENCY_WTIME_ID = Inventec.Common.TypeConvert.Parse.ToInt64(GetStringValueInSingleValueDictionaryByKey("EMERGENCY_WTIME_ID"));
                    item.END_DEPARTMENT_ID = Inventec.Common.TypeConvert.Parse.ToInt64(GetStringValueInSingleValueDictionaryByKey("END_DEPARTMENT_ID"));
                    item.CLINICAL_NOTE = GetStringValueInSingleValueDictionaryByKey("CLINICAL_NOTE");
                    item.DOCTOR_LOGINNAME = GetStringValueInSingleValueDictionaryByKey("DOCTOR_LOGINNAME");
                    item.DOCTOR_USERNAME = GetStringValueInSingleValueDictionaryByKey("DOCTOR_USERNAME");
                    item.END_CODE = GetStringValueInSingleValueDictionaryByKey("END_CODE");
                    item.END_LOGINNAME = GetStringValueInSingleValueDictionaryByKey("END_LOGINNAME");
                    item.END_CODE = GetStringValueInSingleValueDictionaryByKey("END_CODE");
                    item.END_USERNAME = GetStringValueInSingleValueDictionaryByKey("END_USERNAME");
                    item.EXTRA_END_CODE = GetStringValueInSingleValueDictionaryByKey("EXTRA_END_CODE");
                    item.HOSPITALIZATION_REASON = GetStringValueInSingleValueDictionaryByKey("HOSPITALIZATION_REASON");
                    item.HRM_KSK_CODE = GetStringValueInSingleValueDictionaryByKey("HRM_KSK_CODE");
                    item.ICD_CAUSE_NAME = GetStringValueInSingleValueDictionaryByKey("ICD_CAUSE_NAME");
                    item.ICD_CAUSE_CODE = GetStringValueInSingleValueDictionaryByKey("ICD_CAUSE_CODE");
                    item.ICD_CODE = GetStringValueInSingleValueDictionaryByKey("ICD_CODE");
                    item.ICD_NAME = GetStringValueInSingleValueDictionaryByKey("ICD_NAME");
                    item.ICD_SUB_CODE = GetStringValueInSingleValueDictionaryByKey("ICD_SUB_CODE");
                    item.ICD_TEXT = GetStringValueInSingleValueDictionaryByKey("ICD_TEXT");
                    item.IN_ICD_CODE = GetStringValueInSingleValueDictionaryByKey("IN_ICD_CODE");
                    item.IN_DATE = Inventec.Common.TypeConvert.Parse.ToInt64(GetStringValueInSingleValueDictionaryByKey("IN_DATE"));
                    item.IN_ICD_CODE = GetStringValueInSingleValueDictionaryByKey("IN_ICD_CODE");
                    item.IN_ICD_NAME = GetStringValueInSingleValueDictionaryByKey("IN_ICD_NAME");
                    item.IN_ICD_SUB_CODE = GetStringValueInSingleValueDictionaryByKey("IN_ICD_SUB_CODE");
                    item.IN_ICD_TEXT = GetStringValueInSingleValueDictionaryByKey("IN_ICD_TEXT");
                    item.IN_LOGINNAME = GetStringValueInSingleValueDictionaryByKey("IN_LOGINNAME");
                    item.IN_ICD_CODE = GetStringValueInSingleValueDictionaryByKey("IN_ICD_CODE");
                    item.IN_TIME = Inventec.Common.TypeConvert.Parse.ToInt64(GetStringValueInSingleValueDictionaryByKey("IN_TIME"));
                    item.IN_USERNAME = GetStringValueInSingleValueDictionaryByKey("IN_USERNAME");
                    item.MAIN_CAUSE = GetStringValueInSingleValueDictionaryByKey("MAIN_CAUSE");
                    item.MEDI_ORG_CODE = GetStringValueInSingleValueDictionaryByKey("MEDI_ORG_CODE");
                    item.MEDI_ORG_NAME = GetStringValueInSingleValueDictionaryByKey("MEDI_ORG_NAME");
                    item.IN_USERNAME = GetStringValueInSingleValueDictionaryByKey("IN_USERNAME");
                    item.OUT_CODE = GetStringValueInSingleValueDictionaryByKey("OUT_CODE");
                    item.PATIENT_CONDITION = GetStringValueInSingleValueDictionaryByKey("PATIENT_CONDITION");
                    item.PROVISIONAL_DIAGNOSIS = GetStringValueInSingleValueDictionaryByKey("PROVISIONAL_DIAGNOSIS");
                    item.NEED_SICK_LEAVE_CERT = Inventec.Common.TypeConvert.Parse.ToInt16(GetStringValueInSingleValueDictionaryByKey("NEED_SICK_LEAVE_CERT"));
                    item.OUT_DATE = Inventec.Common.TypeConvert.Parse.ToInt64(GetStringValueInSingleValueDictionaryByKey("OUT_DATE"));
                    item.OUT_TIME = Inventec.Common.TypeConvert.Parse.ToInt64(GetStringValueInSingleValueDictionaryByKey("OUT_TIME"));
                    item.SICK_HEIN_CARD_NUMBER = GetStringValueInSingleValueDictionaryByKey("SICK_HEIN_CARD_NUMBER");
                    item.STORE_CODE = GetStringValueInSingleValueDictionaryByKey("STORE_CODE");
                    item.STORE_TIME = Inventec.Common.TypeConvert.Parse.ToInt64(GetStringValueInSingleValueDictionaryByKey("STORE_TIME"));
                    item.SUBCLINICAL_RESULT = GetStringValueInSingleValueDictionaryByKey("SUBCLINICAL_RESULT");
                    item.SUBCLINICAL_RESULT = GetStringValueInSingleValueDictionaryByKey("SUBCLINICAL_RESULT");
                    item.TDL_HEIN_CARD_NUMBER = GetStringValueInSingleValueDictionaryByKey("TDL_HEIN_CARD_NUMBER");
                    item.TDL_HEIN_MEDI_ORG_CODE = GetStringValueInSingleValueDictionaryByKey("TDL_HEIN_MEDI_ORG_CODE");
                    item.TDL_HEIN_MEDI_ORG_NAME = GetStringValueInSingleValueDictionaryByKey("TDL_HEIN_MEDI_ORG_NAME");
                    item.TDL_PATIENT_ACCOUNT_NUMBER = GetStringValueInSingleValueDictionaryByKey("TDL_PATIENT_ACCOUNT_NUMBER");
                    item.TDL_PATIENT_CAREER_NAME = GetStringValueInSingleValueDictionaryByKey("TDL_PATIENT_CAREER_NAME");
                    item.TDL_PATIENT_COMMUNE_CODE = GetStringValueInSingleValueDictionaryByKey("TDL_PATIENT_COMMUNE_CODE");
                    item.TDL_PATIENT_DISTRICT_CODE = GetStringValueInSingleValueDictionaryByKey("TDL_PATIENT_DISTRICT_CODE");
                    item.SUBCLINICAL_RESULT = GetStringValueInSingleValueDictionaryByKey("SUBCLINICAL_RESULT");
                    item.TDL_PATIENT_DOB = Inventec.Common.TypeConvert.Parse.ToInt64(GetStringValueInSingleValueDictionaryByKey("TDL_PATIENT_DOB"));
                    item.TDL_PATIENT_IS_HAS_NOT_DAY_DOB = Inventec.Common.TypeConvert.Parse.ToInt16(GetStringValueInSingleValueDictionaryByKey("TDL_PATIENT_IS_HAS_NOT_DAY_DOB"));
                    item.TDL_PATIENT_FIRST_NAME = GetStringValueInSingleValueDictionaryByKey("TDL_PATIENT_FIRST_NAME");
                    item.TDL_PATIENT_LAST_NAME = GetStringValueInSingleValueDictionaryByKey("TDL_PATIENT_LAST_NAME");
                    item.TDL_PATIENT_MILITARY_RANK_NAME = GetStringValueInSingleValueDictionaryByKey("TDL_PATIENT_MILITARY_RANK_NAME");
                    item.TDL_PATIENT_MOBILE = GetStringValueInSingleValueDictionaryByKey("TDL_PATIENT_MOBILE");
                    item.TDL_PATIENT_NATIONAL_NAME = GetStringValueInSingleValueDictionaryByKey("TDL_PATIENT_NATIONAL_NAME");
                    item.TDL_PATIENT_PHONE = GetStringValueInSingleValueDictionaryByKey("TDL_PATIENT_PHONE");
                    item.TDL_PATIENT_PROVINCE_CODE = GetStringValueInSingleValueDictionaryByKey("TDL_PATIENT_PROVINCE_CODE");
                    item.TDL_PATIENT_RELATIVE_NAME = GetStringValueInSingleValueDictionaryByKey("TDL_PATIENT_RELATIVE_NAME");
                    item.TDL_PATIENT_RELATIVE_TYPE = GetStringValueInSingleValueDictionaryByKey("TDL_PATIENT_RELATIVE_TYPE");
                    item.TDL_PATIENT_TAX_CODE = GetStringValueInSingleValueDictionaryByKey("TDL_PATIENT_TAX_CODE");
                    item.TDL_PATIENT_WORK_PLACE = GetStringValueInSingleValueDictionaryByKey("TDL_PATIENT_WORK_PLACE");
                    item.TDL_PATIENT_WORK_PLACE_NAME = GetStringValueInSingleValueDictionaryByKey("TDL_PATIENT_WORK_PLACE_NAME");
                    item.TRANSFER_IN_CODE = GetStringValueInSingleValueDictionaryByKey("TRANSFER_IN_CODE");
                    item.TRANSFER_IN_ICD_CODE = GetStringValueInSingleValueDictionaryByKey("TRANSFER_IN_ICD_CODE");
                    item.TRANSFER_IN_ICD_NAME = GetStringValueInSingleValueDictionaryByKey("TRANSFER_IN_ICD_NAME");
                    item.TRANSFER_IN_MEDI_ORG_CODE = GetStringValueInSingleValueDictionaryByKey("TRANSFER_IN_MEDI_ORG_CODE");
                    item.TRANSFER_IN_MEDI_ORG_NAME = GetStringValueInSingleValueDictionaryByKey("TRANSFER_IN_MEDI_ORG_NAME");
                    item.TREATMENT_DAY_COUNT = Inventec.Common.TypeConvert.Parse.ToDecimal(GetStringValueInSingleValueDictionaryByKey("TREATMENT_DAY_COUNT"));
                    item.TREATMENT_DIRECTION = GetStringValueInSingleValueDictionaryByKey("TREATMENT_DIRECTION");
                    item.TREATMENT_METHOD = GetStringValueInSingleValueDictionaryByKey("TREATMENT_METHOD");
                    item.USED_MEDICINE = GetStringValueInSingleValueDictionaryByKey("USED_MEDICINE");
                    item.BED_CODE = GetStringValueInSingleValueDictionaryByKey("BED_CODE");
                    item.BED_ROOM_CODE = GetStringValueInSingleValueDictionaryByKey("BED_ROOM_CODE");
                    item.BED_ROOM_NAME = GetStringValueInSingleValueDictionaryByKey("BED_ROOM_NAME");
                    item.PATIENT_TYPE_NAME = GetStringValueInSingleValueDictionaryByKey("PATIENT_TYPE_NAME");
                    item.PATIENT_TYPE_CODE = GetStringValueInSingleValueDictionaryByKey("PATIENT_TYPE_CODE");
                    item.BED_LOG_BED_CODE = GetStringValueInSingleValueDictionaryByKey("BED_LOG_BED_CODE");
                    item.BED_LOG_BED_NAME = GetStringValueInSingleValueDictionaryByKey("BED_LOG_BED_NAME");
                    item.ORDER_SHEET = GetStringValueInSingleValueDictionaryByKey(Mps000062ExtendSingleKey.ORDER_SHEET);
                    if (itemIndex > 0)
                    {
                        item.PRIVIOUS_TRACKING_DATE_STR = GetPriviousTrackingDate(itemIndex - 1);
                    }
                    if (mps000062ADOExt.Mps000062ADOs.Count > itemIndex + 1)
                        item.NEXT_TRACKING_DATE_STR = GetPriviousTrackingDate(itemIndex + 1);
                    itemIndex++;
                }
                success = xtraReportStore.ReadTemplate(System.IO.Path.GetFullPath(fileName));
                success = success && singleTag.ProcessData(xtraReportStore, singleValueDictionary);
                success = success && objectTag.AddObjectData<Mps000062ExtADO>(xtraReportStore, mps000062ADOExt.Mps000062ADOs);
                //Inventec.Common.Logging.LogSystem.Debug(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => success), success) + Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => mps000062ADOExt.Mps000062ADOs), mps000062ADOExt.Mps000062ADOs));
            }
            catch (Exception ex)
            {
                success = false;
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            return success;
        }
        private void ProcessAddKeyMergeDay(List<ExpMestMetyReqADO> SortIntructionTime, Mps000062ExtADO item)
        {
            try
            {

                var groupIntructionTime = SortIntructionTime.GroupBy(o => o.INTRUCTION_TIME);

                Inventec.Common.Logging.LogSystem.Debug(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => SortIntructionTime.Select(o => o.TDL_SERVICE_REQ_ID)), SortIntructionTime.Select(o => o.TDL_SERVICE_REQ_ID)));

                List<Mps62ADO> lstAdo = new List<Mps62ADO>();
                foreach (var it in groupIntructionTime)
                {
                    var groupMedicineType = it.GroupBy(o => o.MEDICINE_TYPE_CODE);
                    foreach (var itMedicineType in groupMedicineType)
                    {
                        Mps62ADO ado = new Mps62ADO();
                        ado.MedicineTypeCode = itMedicineType.Key;
                        ado.List = itMedicineType.ToList();
                        ado.Dates = BuildDateString(itMedicineType.OrderBy(o=>o.USE_TIME ?? o.INTRUCTION_DATE).Select(o => Inventec.Common.DateTime.Convert.TimeNumberToDateString(o.USE_TIME ?? o.INTRUCTION_DATE)).Distinct().ToList());
                        ado.TotalDateNumber = itMedicineType.Select(o => o.USE_TIME ?? o.INTRUCTION_DATE).Distinct().ToList().Sum();
                        lstAdo.Add(ado);
                    }
                }
                lstAdo = lstAdo.OrderBy(o => o.TotalDateNumber).ToList();
                var groupDates = lstAdo.GroupBy(o => new { o.Dates, o.TotalDateNumber }).ToList();
                foreach (var inStrTime in groupDates)
                {
                    item.MEDICINES_MERGE_DAY___DATA += inStrTime.Key.Dates;
                    item.MEDICINES_MERGE_DAY___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                    item.MEDICINES_MERGE_DAY_HTU___DATA += inStrTime.Key.Dates;
                    item.MEDICINES_MERGE_DAY_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                    item.MEDICINES_MERGE_DAY_HTU_FULL___DATA += inStrTime.Key.Dates;
                    item.MEDICINES_MERGE_DAY_HTU_FULL___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                    List<ExpMestMetyReqADO> it = new List<ExpMestMetyReqADO>();
                    foreach (var il in inStrTime)
                    {
                        it.AddRange(il.List);
                    }
                    item.MEDICINES_MERGE_DAY___DATA += string.Join("", it.Select(o => o.DATA_DAY_REPX).Distinct());
                    item.MEDICINES_MERGE_DAY_HTU___DATA += string.Join("", it.Select(o => o.DATA_DAY_REPX).Distinct());
                    item.MEDICINES_MERGE_DAY_HTU_FULL___DATA += string.Join("", it.Select(o => o.DATA_DAY_HTU_FULL_REPX).Distinct());
                    long? sthang = it.GroupBy(o => new { o.TDL_SERVICE_REQ_ID, o.REMEDY_COUNT }).Sum(o => o.Key.REMEDY_COUNT ?? 0);
                    if (sthang > 0)
                    {
                        item.MEDICINES_MERGE_DAY___DATA += string.Format("x {0} thang", sthang < 10 ? "0" + sthang : sthang.ToString());
                        item.MEDICINES_MERGE_DAY___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);

                        item.MEDICINES_MERGE_DAY_HTU___DATA += string.Format("x {0} thang", sthang < 10 ? "0" + sthang : sthang.ToString());
                        item.MEDICINES_MERGE_DAY_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);

                        item.MEDICINES_MERGE_DAY_HTU_FULL___DATA += string.Format("x {0} thang", sthang < 10 ? "0" + sthang : sthang.ToString());
                        item.MEDICINES_MERGE_DAY_HTU_FULL___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                    }

                    if (rdo._DicServiceReqs != null && rdo._DicServiceReqs.Count > 0 && rdo._DicServiceReqs.ContainsKey(it.ToList().OrderBy(o => o.TDL_SERVICE_REQ_ID ?? 0).FirstOrDefault().TDL_SERVICE_REQ_ID ?? 0) && !string.IsNullOrEmpty(rdo._DicServiceReqs[it.ToList().OrderBy(o => o.TDL_SERVICE_REQ_ID ?? 0).FirstOrDefault().TDL_SERVICE_REQ_ID ?? 0].ADVISE))
                    {
                        item.MEDICINES_MERGE_DAY___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(" " + rdo._DicServiceReqs[it.ToList().OrderBy(o => o.TDL_SERVICE_REQ_ID ?? 0).FirstOrDefault().TDL_SERVICE_REQ_ID ?? 0].ADVISE, FontStyle.Italic);
                        item.MEDICINES_MERGE_DAY___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);

                        item.MEDICINES_MERGE_DAY_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(" " + rdo._DicServiceReqs[it.ToList().OrderBy(o => o.TDL_SERVICE_REQ_ID ?? 0).FirstOrDefault().TDL_SERVICE_REQ_ID ?? 0].ADVISE, FontStyle.Italic);
                        item.MEDICINES_MERGE_DAY_HTU___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);

                        item.MEDICINES_MERGE_DAY_HTU_FULL___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(" " + rdo._DicServiceReqs[it.ToList().OrderBy(o => o.TDL_SERVICE_REQ_ID ?? 0).FirstOrDefault().TDL_SERVICE_REQ_ID ?? 0].ADVISE, FontStyle.Italic);
                        item.MEDICINES_MERGE_DAY_HTU_FULL___DATA += Inventec.Desktop.Common.HtmlString.ProcessorString.InsertSpacialTag("", Inventec.Desktop.Common.HtmlString.SpacialTag.Tag.Br);
                    }
                }
                Inventec.Common.Logging.LogSystem.Debug(Inventec.Common.Logging.LogUtil.TraceData(Inventec.Common.Logging.LogUtil.GetMemberName(() => item.MEDICINES_MERGE_DAY___DATA), item.MEDICINES_MERGE_DAY___DATA));
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }

        }
        static string BuildDateString(List<string> dateList)
        {
            List<string> lst = new List<string>();
            var groupYear = dateList.GroupBy(o => o.Substring(6, 4));
            foreach (var item in groupYear)
            {
                if (item.Distinct().Count() == 1)
                    lst.Add(item.ToList()[0]);
                else
                {
                    var groupMonth = item.GroupBy(o => o.Substring(3, 2));
                    int count = 0;
                    foreach (var dt in groupMonth)
                    {
                        count++;
                        string data = "";
                        if (dt.Distinct().Count() == 1)
                            data = dt.ToList()[0].Substring(0, 5);
                        else
                        {
                            data = string.Join(",", dt.ToList().Select(o => o.Substring(0, 2)).Distinct()) + "/" + dt.Key;
                        }
                        if (count == groupMonth.Count())
                            data += "/" + item.Key;
                        lst.Add(data);
                    }
                }
            }
            return string.Format("({0})", string.Join("+", lst));
        }
        string GetUsedDayCounting(ExpMestMetyReqADO medi)
        {
            string value = "";
            try
            {
                // Việc bổ sung: cộng thêm số lần/ngày sử dụng thuốc trước đó (PREVIOUS_USING_COUNT) khi đếm số ngày dùng thuốc.
                // Cấu hình HIS.Desktop.Plugins.TrackingPrint.UsedDayCountingAddPreviousUseDay:
                //   = 1  -> cộng thêm PreviousUseDay vào số đếm hiện tại (định dạng hiển thị vẫn theo UsedDayCountingFormatOption)
                //   khác -> giữ nguyên xử lý như cũ (previousUseDay = 0 nên kết quả không đổi)
                long previousUseDay = (rdo._WorkPlaceSDO.UsedDayCountingAddPreviousUseDay == 1) ? (medi.PREVIOUS_USING_COUNT ?? 0) : 0;

                // Định dạng đọc số thành chữ (currency to Vietnamese) chỉ áp dụng cho nhóm Gây nghiện (2.4) / Hướng thần (2.5)
                bool isVneseFormat = rdo._WorkPlaceSDO.UsedDayCountingFormatOption == 1
                    && (medi.MEDICINE_GROUP_ID == IMSys.DbConfig.HIS_RS.HIS_MEDICINE_GROUP.ID__GN || medi.MEDICINE_GROUP_ID == IMSys.DbConfig.HIS_RS.HIS_MEDICINE_GROUP.ID__HT);//GayNghien..2.4 //HuongThan..2.5

                if (rdo._WorkPlaceSDO.UsedDayCountingOption == 1)
                {
                    long numberHN = (medi.NUMBER_H_N ?? 0) + previousUseDay;
                    if (isVneseFormat)
                    {
                        value += numberHN > 0 ? "- " + Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(String.Format("({0})", Inventec.Common.String.Convert.CurrencyToVneseString(numberHN.ToString()).Trim()) + "", FontStyle.Bold) + " -" : "";
                    }
                    else
                    {
                        value += numberHN > 0 ? "- " + Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(String.Format("({0})", numberHN) + "", FontStyle.Bold) + " -" : "";
                    }
                }
                else if (rdo._WorkPlaceSDO.UsedDayCountingOption == 2)
                {
                    long numberByType = (medi.NUMBER_BY_TYPE ?? 0) + previousUseDay;
                    if (isVneseFormat)
                    {
                        value += numberByType > 0 ? "- " + String.Format("({0})", Inventec.Common.String.Convert.CurrencyToVneseString(numberByType.ToString())) + " -" : "";
                    }
                    else
                    {
                        value += numberByType > 0 ? "- " + String.Format("({0})", numberByType) + " -" : "";
                    }
                }
                else if (rdo._WorkPlaceSDO.UsedDayCountingOption == 3)
                {
                    long numberUseAndActive = (medi.NUMBER_USE_AND_ACTIVE ?? 0) + previousUseDay;
                    if (isVneseFormat)
                    {
                        value += numberUseAndActive > 0 ? "- " + Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(String.Format("({0})", Inventec.Common.String.Convert.CurrencyToVneseString(numberUseAndActive.ToString()).Trim()) + "", FontStyle.Bold) : "";
                    }
                    else
                    {
                        value += numberUseAndActive > 0 ? "- " + Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(String.Format("({0})", numberUseAndActive) + "", FontStyle.Bold) : "";
                    }
                }
                else if (rdo._WorkPlaceSDO.UsedDayCountingOption == 4)
                {
                    // Ưu tiên đếm theo loại (NUMBER_BY_TYPE); nếu không có thì dùng NUMBER_H_N. Việc chọn trường vẫn theo giá trị gốc để giữ nguyên logic cũ.
                    if (isVneseFormat)
                    {
                        if (medi.NUMBER_BY_TYPE != null && medi.NUMBER_BY_TYPE > 0)
                        {
                            long numberByType = medi.NUMBER_BY_TYPE.Value + previousUseDay;
                            value += "- " + String.Format("({0})", Inventec.Common.String.Convert.CurrencyToVneseString(numberByType.ToString()).Trim()) + " -";
                        }
                        else
                        {
                            long numberHN = (medi.NUMBER_H_N ?? 0) + previousUseDay;
                            value += numberHN > 0 ? "- " + String.Format("({0})", Inventec.Common.String.Convert.CurrencyToVneseString(numberHN.ToString()).Trim()) + " -" : "";
                        }
                    }
                    else
                    {
                        if (medi.NUMBER_BY_TYPE != null && medi.NUMBER_BY_TYPE > 0)
                        {
                            long numberByType = medi.NUMBER_BY_TYPE.Value + previousUseDay;
                            value += "- " + String.Format("({0})", numberByType) + " -";
                        }
                        else
                        {
                            long numberHN = (medi.NUMBER_H_N ?? 0) + previousUseDay;
                            value += numberHN > 0 ? "- " + String.Format("({0})", numberHN) + " -" : "";
                        }
                    }
                }
                else if (rdo._WorkPlaceSDO.UsedDayCountingOption == 5)
                {
                    // NUMBER_OF_USE_IN_DAY có dạng "N" hoặc "N.i" (N: số ngày, i: chỉ số phân biệt trong ngày) -> cộng previousUseDay vào phần số nguyên N
                    string numberOfUseInDay = GetNumberOfUseInDayWithPreviousUseDay(medi.NUMBER_OF_USE_IN_DAY, previousUseDay);
                    if (isVneseFormat)
                    {
                        value += !String.IsNullOrEmpty(numberOfUseInDay) ? "- " + String.Format("({0})", Inventec.Common.String.Convert.CurrencyToVneseString(numberOfUseInDay).Trim()) + " -" : "";
                    }
                    else
                    {
                        value += !String.IsNullOrEmpty(numberOfUseInDay) ? "- " + String.Format("({0})", numberOfUseInDay) + " -" : "";
                    }
                }
                else if (rdo._WorkPlaceSDO.UsedDayCountingOption == 6)
                {
                    long numberActiveIngr = (medi.NUMBER_ACTIVE_INGR ?? 0) + previousUseDay;
                    if (isVneseFormat)
                    {
                        value += numberActiveIngr > 0 ? "- " + Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(String.Format("({0})", Inventec.Common.String.Convert.CurrencyToVneseString(numberActiveIngr.ToString()).Trim()) + "", FontStyle.Bold) : "";
                    }
                    else
                    {
                        value += numberActiveIngr > 0 ? "- " + Inventec.Desktop.Common.HtmlString.ProcessorString.InsertFontStyle(String.Format("({0})", numberActiveIngr) + "", FontStyle.Bold) : "";
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);

                return "";
            }
            return value;
        }

        /// <summary>
        /// Cộng thêm số ngày sử dụng thuốc trước đó vào phần số nguyên của chuỗi "số lần sử dụng trong ngày".
        /// Chuỗi có dạng "N" hoặc "N.i" (N: số ngày sử dụng, i: chỉ số phân biệt trong cùng ngày).
        /// Chỉ cộng khi previousUseDay > 0 để giữ nguyên hiển thị cũ khi không bật cấu hình UsedDayCountingAddPreviousUseDay.
        /// </summary>
        string GetNumberOfUseInDayWithPreviousUseDay(string numberOfUseInDay, long previousUseDay)
        {
            try
            {
                if (previousUseDay <= 0 || String.IsNullOrEmpty(numberOfUseInDay))
                    return numberOfUseInDay;

                string[] parts = numberOfUseInDay.Split('.');
                long intPart;
                if (Int64.TryParse(parts[0], out intPart))
                {
                    parts[0] = (intPart + previousUseDay).ToString();
                    return String.Join(".", parts);
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
            return numberOfUseInDay;
        }

        string GetPriviousTrackingDate(int index)
        {
            string value = "";
            try
            {
                if (mps000062ADOExt != null && mps000062ADOExt.Mps000062ADOs != null && mps000062ADOExt.Mps000062ADOs.Count > index)
                    value = mps000062ADOExt.Mps000062ADOs[index].TRACKING_DATE_STR;
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
            return value;
        }

        object GetValueInSingleValueDictionaryByKey(string key)
        {
            object vl = null;
            try
            {
                if (singleValueDictionary.ContainsKey(key))
                    vl = singleValueDictionary[key];
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            return vl;
        }

        string GetStringValueInSingleValueDictionaryByKey(string key)
        {
            string vl = "";
            try
            {
                var obj = GetValueInSingleValueDictionaryByKey(key);
                vl = (obj != null ? obj.ToString() : "");
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            return vl;
        }

        private bool ProcessDataWord()
        {
            bool success = false;
            try
            {
                Inventec.Common.TemplaterExport.ProcessSingleTag singleTag = new Inventec.Common.TemplaterExport.ProcessSingleTag();
                Inventec.Common.TemplaterExport.ProcessBarCodeTag barCodeTag = new Inventec.Common.TemplaterExport.ProcessBarCodeTag();
                Inventec.Common.TemplaterExport.ProcessObjectTag objectTag = new Inventec.Common.TemplaterExport.ProcessObjectTag();

                mps000062ADOExt.Mps000062ADOs = (from m in this._Mps000062ADOs select new Mps000062ExtADO(m)).ToList();
                mps000062ADOExt.WorkPlaceSDO = rdo._WorkPlaceSDO;
                mps000062ADOExt.SingleValueDictionary = singleValueDictionary;

                foreach (var item in mps000062ADOExt.Mps000062ADOs)
                {
                    item.RemedyCountADOs = this._RemedyCountADOs.Where(o => o.TRACKING_ID == item.ID).ToList();
                    item.ExpMestMatyReqADOs = this._ExpMestMatyReqADOs.Where(o => o.TRACKING_ID == item.ID).ToList();
                    item.ServiceReqMetyADOs = this._ServiceReqMetyADOs.Where(o => o.TRACKING_ID == item.ID).ToList();
                    item.ServiceReqMatyADOs = this._ServiceReqMatyADOs.Where(o => o.TRACKING_ID == item.ID).ToList();
                    item.ServiceCLSs = this._ServiceCLSs.Where(o => o.TRACKING_ID == item.ID).ToList();
                    item.Cares = rdo._Cares.Where(o => o.TRACKING_ID == item.ID).ToList();
                    item.CareDetails = rdo._CareDetails.Where(o => o.TRACKING_ID == item.ID).ToList();
                    item.MedicalInstructions = this._MedicalInstructions.Where(o => o.TRACKING_ID == item.ID).ToList();
                    item.Bloods = this._Bloods.Where(o => o.TRACKING_ID == item.ID).ToList();
                    item.ExamServices = this._ExamServices.Where(o => o.TRACKING_ID == item.ID).ToList();
                    item.TTServices = this._TTServices.Where(o => o.TRACKING_ID == item.ID).ToList();
                    item.ImpMestMedicineADOs = this._ImpMestMedicineADOs.Where(o => o.TRACKING_ID == item.ID).ToList();
                    item.ImpMestMaterialADOs = this._ImpMestMaterialADOs.Where(o => o.TRACKING_ID == item.ID).ToList();
                    item.MedicineLineADOs = this.MedicineLineADOs.Where(o => o.TRACKING_ID == item.ID).ToList();
                    item.ExpMestMetyReqADOs = this._ExpMestMetyReqADOCommons.Where(o => o.TRACKING_ID == item.ID).ToList();

                    item.MedicinesInfusion = this._ExpMestMetyReqADOCommonsMix.Where(o => o.TRACKING_ID == item.ID).ToList();
                    item.MedicinesDuTru = this._ExpMestMetyReqADOCommonsDuTru.Where(o => o.TRACKING_ID == item.ID).ToList();
                    item.MedicinesTHDT = this._ExpMestMetyReqADOCommonsTHDT.Where(o => o.USED_FOR_TRACKING_ID == item.ID).ToList();
                    item.MediInfusionDutru = this._MediInfusionDutru.Where(o => o.TRACKING_ID == item.ID).ToList();
                    item.MediInfusionTHDT = this._MediInfusionTHDT.Where(o => o.USED_FOR_TRACKING_ID == item.ID).ToList();
                    item.ServiceReq = this.lstServiceReqs.Where(o => o.TRACKING_ID == item.ID).ToList();
                    item.ServiceReqDuTru = this._ServiceReqDuTrus.Where(o => o.TRACKING_ID == item.ID).ToList();
                    item.ServiceReqTHDT = this._ServiceReqTHDT.Where(o => o.USED_FOR_TRACKING_ID == item.ID).ToList();
                    item.MaterialsDuTru = this._ExpMestMatyReqADOsDuTru.Where(o => o.TRACKING_ID == item.ID).ToList();
                    item.MaterialsTHDT = this._ExpMestMatyReqADOsTHDT.Where(o => o.USED_FOR_TRACKING_ID == item.ID).ToList();
                    item.ServiceCLSOrder = this._ServiceCLSOrders.Where(o => o.TRACKING_ID == item.ID).ToList();
                    item.ServiceCLSOrder = this._ServiceCLSSplitXNs.Where(o => o.TRACKING_ID == item.ID).ToList();
                    item.ImpMestBlood = this._ImpMestBloodADOs.Where(o => o.TRACKING_ID == item.ID).ToList();
                    item.Ration = this._SereServRationADO.Where(o => o.TRACKING_ID == item.ID).ToList();
                }
                success = templaterExportStore.ReadTemplate(System.IO.Path.GetFullPath(fileName));
                success = success && barCodeTag.ProcessData(templaterExportStore, dicImage);
                success = success && singleTag.ProcessData(templaterExportStore, singleValueDictionary);
                //List<Mps000062ADOExt> mps000062ADOExts = new List<Mps000062ADOExt>();
                //mps000062ADOExts.Add(mps000062ADOExt);
                success = success && objectTag.AddObjectData(templaterExportStore, mps000062ADOExt.Mps000062ADOs);
            }
            catch (Exception ex)
            {
                success = false;
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            return success;
        }

        private void SetSingleKey()
        {
            try
            {
                SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.EXECUTE_TIME_DHST, this._EXECUE_TIME_DHST));
                if (_SingleKeyTamThans != null && _SingleKeyTamThans.Count > 0)
                {
                    for (int i = 0; i < _SingleKeyTamThans.Count; i++)
                    {
                        if (i == 4)
                            break;
                        switch (i)
                        {
                            case 0:
                                SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.NGAY_1, _SingleKeyTamThans[i].TRACKING_DATE_STR));
                                SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.Y_LENH_1, _SingleKeyTamThans[i].Y_LENH));
                                break;
                            case 1:
                                SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.NGAY_2, _SingleKeyTamThans[i].TRACKING_DATE_STR));
                                SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.Y_LENH_2, _SingleKeyTamThans[i].Y_LENH));
                                break;
                            case 2:
                                SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.NGAY_3, _SingleKeyTamThans[i].TRACKING_DATE_STR));
                                SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.Y_LENH_3, _SingleKeyTamThans[i].Y_LENH));
                                break;
                            case 3:
                                SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.NGAY_4, _SingleKeyTamThans[i].TRACKING_DATE_STR));
                                SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.Y_LENH_4, _SingleKeyTamThans[i].Y_LENH));
                                break;
                        }
                    }
                }
                if (rdo._Treatment != null)
                {
                    SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.AGE, AgeUtil.CalculateFullAge(rdo._Treatment.TDL_PATIENT_DOB)));

                    if (this._Mps000062ADOs != null && this._Mps000062ADOs.Count > 0)
                    {
                        SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.AGE_TRACKING, AgeUtil.CalculateFullAge(rdo._Treatment.TDL_PATIENT_DOB, this._Mps000062ADOs.FirstOrDefault().TRACKING_TIME)));
                    }
                }
                if (rdo._Trackings != null && rdo._Trackings.Count > 0)
                {
                    var dataTracking = rdo._Trackings.FirstOrDefault();
                    var TrackingLast = rdo._Trackings.OrderByDescending(o => o.TRACKING_TIME).FirstOrDefault();

                    if (rdo._Trackings.Count == 1)
                    {
                        SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.ICD_CODE_BY_TRACKING, dataTracking.ICD_CODE));
                        SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.ICD_NAME_BY_TRACKING, dataTracking.ICD_NAME));
                        SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.ICD_SUB_CODE_BY_TRACKING, dataTracking.ICD_SUB_CODE));
                        SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.ICD_TEXT_BY_TRACKING, dataTracking.ICD_TEXT));
                        SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.ICD_DIFF_CODE, dataTracking.ICD_DIFF_CODE));
                        SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.ICD_DIFF_TEXT, dataTracking.ICD_DIFF_TEXT));
                    }
                    else
                    {
                        SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.ICD_CODE_BY_TRACKING, TrackingLast.ICD_CODE));
                        SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.ICD_NAME_BY_TRACKING, TrackingLast.ICD_NAME));
                        SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.ICD_SUB_CODE_BY_TRACKING, TrackingLast.ICD_SUB_CODE));
                        SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.ICD_TEXT_BY_TRACKING, TrackingLast.ICD_TEXT));
                        SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.ICD_DIFF_CODE, dataTracking.ICD_DIFF_CODE));
                        SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.ICD_DIFF_TEXT, dataTracking.ICD_DIFF_TEXT));
                    }
                    SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.DEPARTMENT_CODE, TrackingLast.DEPARTMENT_CODE));
                    SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.DEPARTMENT_NAME, TrackingLast.DEPARTMENT_NAME));
                    SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.ROOM_CODE, TrackingLast.ROOM_CODE));
                    SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.ROOM_NAME, TrackingLast.ROOM_NAME));

                    long? OrderSheet = dataTracking.SHEET_ORDER;
                    for (int i = 0; i < rdo._Trackings.Count; i++)
                    {
                        //long OrderSheet = rdo._Trackings.Min(o => o.SHEET_ORDER.Value) > 0 ? rdo._Trackings.Min(o => o.SHEET_ORDER.Value): 1;

                        if (rdo._Trackings[i].SHEET_ORDER < dataTracking.SHEET_ORDER)
                        {
                            OrderSheet = rdo._Trackings[i].SHEET_ORDER;
                        }
                    }
                    Inventec.Common.Logging.LogSystem.Warn("OrderSheet: " + OrderSheet);
                    SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.ORDER_SHEET, OrderSheet == null ? 1 : OrderSheet.Value));
                }
                if (rdo._TreatmentBedRooms != null && rdo._TreatmentBedRooms.Count() > 0)
                {
                    string bedCodeStr = "";
                    string bedNameStr = "";
                    string bedRoomCodeStr = "";
                    string bedRoomNameStr = "";
                    if (rdo._TreatmentBedRooms.Count() == 1)
                    {
                        var treatmentBedRoom = rdo._TreatmentBedRooms.First();
                        bedCodeStr = treatmentBedRoom.BED_CODE;
                        bedNameStr = treatmentBedRoom.BED_NAME;
                        bedRoomCodeStr = treatmentBedRoom.BED_ROOM_CODE;
                        bedRoomNameStr = treatmentBedRoom.BED_ROOM_NAME;
                    }
                    else
                    {
                        var _TreatmentBedRoomsDistinct = rdo._TreatmentBedRooms.Distinct().ToList();
                        foreach (var item in _TreatmentBedRoomsDistinct)
                        {
                            bedCodeStr += !String.IsNullOrEmpty(item.BED_CODE) ? (item.BED_CODE + ";") : "";
                            bedNameStr += !String.IsNullOrEmpty(item.BED_NAME) ? (item.BED_NAME + ";") : "";
                            bedRoomCodeStr += !String.IsNullOrEmpty(item.BED_ROOM_CODE) ? (item.BED_ROOM_CODE + ";") : "";
                            bedRoomNameStr += !String.IsNullOrEmpty(item.BED_ROOM_NAME) ? (item.BED_ROOM_NAME + ";") : "";
                        }
                        if (bedCodeStr.Length > 0)
                            bedCodeStr = bedCodeStr.Remove(bedCodeStr.Length - 1, 1);
                        if (bedNameStr.Length > 0)
                            bedNameStr = bedNameStr.Remove(bedNameStr.Length - 1, 1);
                        if (bedRoomCodeStr.Length > 0)
                            bedRoomCodeStr = bedRoomCodeStr.Remove(bedRoomCodeStr.Length - 1, 1);
                        if (bedRoomNameStr.Length > 0)
                            bedRoomNameStr = bedRoomNameStr.Remove(bedRoomNameStr.Length - 1, 1);
                    }
                    SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.BED_CODE, bedCodeStr));
                    SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.BED_NAME, bedNameStr));
                    SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.BED_ROOM_CODE, bedRoomCodeStr));
                    SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.BED_ROOM_NAME, bedRoomNameStr));
                }
                if (rdo.PatientTypeAlter != null)
                    SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.HEIN_CARD_ADDRESS, rdo.PatientTypeAlter.ADDRESS));
                SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.PHONE, ""));
                SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.BED_LOG_BED_CODE, rdo.BedLog?.BED_CODE));
                SetSingleKey(new KeyValue(Mps000062ExtendSingleKey.BED_LOG_BED_NAME, rdo.BedLog?.BED_NAME));
                AddObjectKeyIntoListkey<Mps000062SingleKey>(rdo._WorkPlaceSDO, false);
                AddObjectKeyIntoListkey<HIS_TREATMENT>(rdo._Treatment);
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
        }

        public override string ProcessPrintLogData()
        {
            string log = "";
            try
            {
                log = "Mã điều trị: " + rdo._Treatment.TREATMENT_CODE;
            }
            catch (Exception ex)
            {
                log = "";
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            return log;
        }

        public override string ProcessUniqueCodeData()
        {
            string result = "";
            try
            {
                if (rdo != null && rdo._Trackings != null)
                {
                    string treatmentCode = "TREATMENT_CODE:" + rdo._Treatment.TREATMENT_CODE;
                    List<string> trackingIds = new List<string>();
                    foreach (var item in rdo._Trackings.Select(s => s.ID).Distinct().ToList())
                    {
                        trackingIds.Add("HIS_TRACKING:" + item);
                    }

                    string trackingId = string.Join(",", trackingIds);
                    result = String.Format("{0} {1} {2}", printTypeCode, treatmentCode, trackingId);
                }
            }
            catch (Exception ex)
            {
                result = "";
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            return result;
        }


        internal void SetImageKey()
        {
            try
            {
                bool isBhytAndAvtNull = true;
                if (rdo._Treatment != null && !String.IsNullOrEmpty(rdo._Treatment.TDL_PATIENT_AVATAR_URL))
                {
                    SetSingleImage(Mps000062ExtendSingleKey.IMG_AVATAR, rdo._Treatment.TDL_PATIENT_AVATAR_URL);
                    isBhytAndAvtNull = false;
                }

                if (isBhytAndAvtNull)
                {
                    SetSingleKey(Mps000062ExtendSingleKey.AVT_AND_BHYT_NULL, "1");
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }
        }

        public void SetSingleImage(string key, string imageUrl)
        {
            try
            {
                MemoryStream stream = Inventec.Fss.Client.FileDownload.GetFile(imageUrl);
                if (stream != null)
                {
                    SetSingleKey(new KeyValue(key, stream.ToArray()));
                }
                else
                {
                    SetSingleKey(new KeyValue(key, ""));
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Warn(ex);
            }

        }

        public void DataMedicine_Merge(List<ExpMestMetyReqADO> Data, List<ExpMestMetyReqADO> Result)
        {
            if (Data != null && Data.Count > 0)
            {
                var dataGroupsIntruction_Merge = Data.OrderBy(o => o.INTRUCTION_DATE).GroupBy(o => o.INTRUCTION_DATE).Select(o => o.ToList()).ToList();

                foreach (var itemIn in dataGroupsIntruction_Merge)
                {
                    if (rdo._WorkPlaceSDO.IsOrderByType == 2)
                    {
                        List<ExpMestMetyReqADO> _dataNews1 = new List<ExpMestMetyReqADO>();
                        var itemOrder = itemIn.OrderByDescending(p => p.MEDICINE_GROUP_NUM_ORDER).ToList();
                        var dataGroups = itemOrder.GroupBy(p => p.MEDICINE_GROUP_NUM_ORDER).Select(p => p.ToList()).ToList();
                        foreach (var itemGr in dataGroups)
                        {
                            var dtGroups = itemGr.OrderByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();
                            _dataNews1.AddRange(dtGroups);
                        }

                        Result.AddRange(_dataNews1);
                    }
                    else if (rdo._WorkPlaceSDO.IsOrderByType == 1)
                    {
                        Result.AddRange(itemIn.OrderByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(p => p.NUMBER_H_N).ThenBy(p => p.USING_COUNT_NUMBER).ToList());

                    }
                    else if (rdo._WorkPlaceSDO.IsOrderByType == 0)
                    {
                        Result.AddRange(itemIn.OrderBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(q => q.ID).ThenBy(p => p.NUMBER_H_N).ThenBy(n => n.USING_COUNT_NUMBER).ToList());
                    }
                    else if (rdo._WorkPlaceSDO.IsOrderByType == 3)
                    {
                        Result.AddRange(itemIn.OrderBy(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(p => p.NUMBER_H_N).ThenBy(n => n.USING_COUNT_NUMBER).ToList());
                    }
                    else if (rdo._WorkPlaceSDO.IsOrderByType == 4)
                    {
                        Result.AddRange(ProcessSortListExpMestMetyReq(itemIn));
                    }
                }
            }
        }

        public List<ExpMestMetyReqADO> DataMedicineGroupByUseTime_Merge(List<ExpMestMetyReqADO> Data)
        {
            List<ExpMestMetyReqADO> Result = new List<ExpMestMetyReqADO>();
            try
            {
                if (Data != null && Data.Count > 0)
                {
                    var dataGroupsIntruction_Merge = Data.OrderBy(o => o.USE_TIME).GroupBy(o => Inventec.Common.DateTime.Convert.TimeNumberToDateString(o.USE_TIME ?? 0)).Select(o => o.ToList()).ToList();

                    foreach (var itemIn in dataGroupsIntruction_Merge)
                    {
                        if (rdo._WorkPlaceSDO.IsOrderByType == 2)
                        {
                            List<ExpMestMetyReqADO> _dataNews1 = new List<ExpMestMetyReqADO>();
                            var itemOrder = itemIn.OrderByDescending(p => p.MEDICINE_GROUP_NUM_ORDER).ToList();
                            var dataGroups = itemOrder.GroupBy(p => p.MEDICINE_GROUP_NUM_ORDER).Select(p => p.ToList()).ToList();
                            foreach (var itemGr in dataGroups)
                            {
                                var dtGroups = itemGr.OrderByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(n => n.NUMBER_H_N).ThenBy(t => t.USING_COUNT_NUMBER).ToList();
                                _dataNews1.AddRange(dtGroups);
                            }

                            Result.AddRange(_dataNews1);
                        }
                        else if (rdo._WorkPlaceSDO.IsOrderByType == 1)
                        {
                            Result.AddRange(itemIn.OrderByDescending(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(p => p.NUMBER_H_N).ThenBy(p => p.USING_COUNT_NUMBER).ToList());

                        }
                        else if (rdo._WorkPlaceSDO.IsOrderByType == 0)
                        {
                            Result.AddRange(itemIn.OrderBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(q => q.ID).ThenBy(p => p.NUMBER_H_N).ThenBy(n => n.USING_COUNT_NUMBER).ToList());
                        }
                        else if (rdo._WorkPlaceSDO.IsOrderByType == 3)
                        {
                            Result.AddRange(itemIn.OrderBy(p => p.NUM_ORDER_BY_USE_FORM).ThenBy(m => m.TDL_SERVICE_REQ_ID).ThenBy(o => o.NUM_ORDER).ThenBy(p => p.NUMBER_H_N).ThenBy(n => n.USING_COUNT_NUMBER).ToList());
                        }
                        else if (rdo._WorkPlaceSDO.IsOrderByType == 4)
                        {
                            Result.AddRange(ProcessSortListExpMestMetyReq(itemIn));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
            }
            return Result;
        }
    }
    class MedicineDongY
    {
        public MedicineDongY() { }
        public long ServiceReqId { get; set; }
        public string Content { get; set; }
    }

    class CalculateMergerData : TFlexCelUserFunction
    {
        internal List<Mps000062ADO> _Mps000062ADOs;

        public override object Evaluate(object[] parameters)
        {
            if (parameters == null || parameters.Length <= 0)
                throw new ArgumentException("Bad parameter count in call to Orders() user-defined function");
            bool result = false;
            try
            {
                int index = int.Parse(parameters[0].ToString());

                if (_Mps000062ADOs != null && _Mps000062ADOs.Count > 0 && index < _Mps000062ADOs.Count - 1)
                {
                    if (_Mps000062ADOs[index].TRACKING_DATE_STR == _Mps000062ADOs[index + 1].TRACKING_DATE_STR)
                    {
                        return true;
                    }
                    else
                    {
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
                Inventec.Common.Logging.LogSystem.Error(ex);
                result = false;
            }
            return result;
        }



    }


    public class Compare : IEqualityComparer<ExpMestMetyReqADO>
    {
        public bool Equals(ExpMestMetyReqADO x, ExpMestMetyReqADO y)
        {
            return
                x.MEDICINE_TYPE_CODE == y.MEDICINE_TYPE_CODE;
        }

        public int GetHashCode(ExpMestMetyReqADO x)
        {
            return (!string.IsNullOrEmpty(x.MEDICINE_TYPE_CODE) ? x.MEDICINE_TYPE_CODE.GetHashCode() : 0);
        }
    }
}