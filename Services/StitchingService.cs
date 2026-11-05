// Services/StitchingService.cs
using CMT_Offline_Testing.Models.Entities;
using CMT_Offline_Testing.Repository.Interfaces;
using CMT_Offline_Testing.Services.Interfaces;


namespace CMT_Offline_Testing.Services
{
    public class StitchingService : IStitchingService
    {
        private readonly ICmtRepository _repository;

        public StitchingService(ICmtRepository repository)
        {
            _repository = repository;
        }

        public async Task ExecuteConfirmationAsync(string bndId)
        {
            // Replicate ABAP EXECUTE_CONF logic
            var stitchingData = await _repository.GetStitchingDataAsync(bndId);

            foreach (var data in stitchingData)
            {
                // Get sales order details
                var salesOrders = await _repository.GetSalesOrdersAsync(
                    data.IhrezE, data.Bstkd, data.Vbeln, data.SoColId, data.SoSize);

                foreach (var so in salesOrders)
                {
                    // Get MPR details for stitching materials
                    var mprDetails = await _repository.GetMprDetailsAsync(so.Vbeln, so.Posnr, so.SoMatnr);

                    foreach (var mpr in mprDetails.Where(m => m.Mtart == "ZSTF"))
                    {
                        // Get production orders
                        var productionOrders = await _repository.GetProductionOrdersAsync(
                            so.Vbeln, so.Posnr, mpr.Matnr);

                        if (!productionOrders.Any())
                        {
                            // Log error: Production Order does not exist
                            continue;
                        }

                        foreach (var aufnr in productionOrders)
                        {
                            // Save confirmation record
                            var confirmation = new StitchingConfirmation
                            {
                                Vbeln = so.Vbeln,
                                Posnr = so.Posnr,
                                BndId = data.BndId,
                                RngId = data.RngId,
                                IhrezE = data.IhrezE,
                                Bstkd = data.Bstkd,
                                Kunnr = so.Kunnr,
                                SoColId = data.SoColId,
                                SoColName = data.SoColName,
                                SizeId = data.SoSize,
                                Matnr = mpr.Matnr,
                                Mtart = mpr.Mtart,
                                Matkl = mpr.Matkl,
                                Aufnr = aufnr,
                                CjcNo = data.CjcNo,
                                Tpcs = data.Tpcs,
                                Usnam = "SYSTEM",
                                CpuDt = DateTime.Now,
                                CpuTm = DateTime.Now.TimeOfDay
                            };

                            await _repository.SaveStitchingConfirmationAsync(confirmation);
                        }
                    }
                }
            }
        }
    }
}