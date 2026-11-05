// Services/MachineLineStatusService.cs
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;
using Virtual_Sweing_Unit_Web_Based.Repositories.Interfaces;
using Virtual_Sweing_Unit_Web_Based.Services.Interfaces;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public class MachineLineStatusService : IMachineLineStatusService
    {
        private readonly IMachineLineStatusRepository _repository;
        private readonly ILogger<MachineLineStatusService> _logger;

        public MachineLineStatusService(
            IMachineLineStatusRepository repository,
            ILogger<MachineLineStatusService> logger)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<IEnumerable<LineMachineSummaryDto>> GetLineSummaryAsync()
        {
            return await _repository.GetLineMachineSummaryAsync();
        }

        //public async Task<IEnumerable<MachineLineStatusDto>> GetMachineDetailsAsync(string? lineId = null)
        //{
        //    return await _repository.GetMachineStatusDetailAsync(lineId);
        //}

        public async Task<IEnumerable<MachineLineStatusDto>> GetMachineDetailsAsync(string? lineId = null, string? status = null)
        {
            return await _repository.GetMachineStatusDetailAsync(lineId, status);
        }
    }
}
