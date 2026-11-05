/**
 * Production Lines UI Module – Clean & Light Design
 * @module ProductionLines
 */
(function () {
    'use strict';

    // ========== Configuration ==========
    const config = {
        apiBase: '/api/lines',
        csrfToken: '',
        debounceDelay: 300
    };

    // ========== State ==========
    const state = {
        lines: [],
        filters: { plant: '', floor: '' },
        currentView: 'grid',
        activeLineId: null
    };

    // ========== Normalization (camelCase from DTO) ==========
    function normalizeLine(line) {
        if (!line) return null;
        const machines = line.assignedMachines ?? line.AssignedMachines ?? [];
        return {
            id: line.lineId ?? line.LineId ?? 0,
            name: line.lineName ?? line.LineName ?? 'Unnamed',
            werks: line.werks ?? line.Werks ?? '',
            floorId: line.floorId ?? line.FloorId ?? '',
            machineCount: line.machineCount ?? line.MachineCount ?? 0,  // ← from DTO
            machines: machines.map(normalizeMachine)
        };
    }

    function normalizeMachine(m) {
        if (!m) return {};
        return {
            id: m.machineId ?? m.MachineId ?? 0,
            name: m.machineName ?? m.MachineName ?? '',
            model: m.machineModel ?? m.MachineModel ?? null,
            tag: m.machineTagNo ?? m.MachineTagNo ?? null,
            category: m.machineCategory ?? m.MachineCategory ?? null,
            brand: m.brandName ?? m.BrandName ?? null,
            type: m.typeName ?? m.TypeName ?? null
        };
    }

    // ========== Escape HTML ==========
    function esc(str) {
        return String(str ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#039;' }[c]));
    }

    // ========== Toast ==========
    function toast(message, type = 'info') {
        const container = document.getElementById('toast-container');
        if (!container) return;
        const bg = { success: 'bg-emerald-500', error: 'bg-red-500', warning: 'bg-amber-500', info: 'bg-blue-500' }[type] || 'bg-blue-500';
        const icon = { success: 'fa-check-circle', error: 'fa-exclamation-circle', warning: 'fa-exclamation-triangle', info: 'fa-info-circle' }[type] || 'fa-info-circle';
        const div = document.createElement('div');
        div.className = `${bg} text-white px-5 py-3 rounded-xl shadow-lg flex items-center gap-3 animate-slide-in-right pointer-events-auto`;
        div.setAttribute('role', 'alert');
        div.innerHTML = `<i class="fas ${icon} text-lg"></i><span class="text-sm font-medium">${esc(message)}</span><button onclick="this.closest('div[role=alert]')?.remove()" class="ml-auto hover:opacity-75"><i class="fas fa-times"></i></button>`;
        container.appendChild(div);
        setTimeout(() => { div.style.opacity = '0'; div.style.transform = 'translateX(100%)'; setTimeout(() => div.remove(), 300); }, 4000);
    }

    // ========== API ==========
    async function api(endpoint, options = {}) {
        const url = `${config.apiBase}${endpoint}`;
        const headers = { 'Content-Type': 'application/json', ...(config.csrfToken && { 'RequestVerificationToken': config.csrfToken }), ...options.headers };
        const res = await fetch(url, { ...options, headers });
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || `HTTP ${res.status}`);
        }
        return res.status === 204 ? null : res.json();
    }

    // ========== Data Loading ==========
    async function loadFilterOptions() {
        const data = await api('/filter-options');
        const populate = (id, items) => {
            const sel = document.getElementById(id);
            if (sel && items?.length) {
                sel.innerHTML = `<option value="">${id === 'plantFilter' ? 'All Plants' : 'All Floors'}</option>` + items.map(v => `<option value="${v}">${v}</option>`).join('');
                // Restore previously selected value if still available
                const prev = id === 'plantFilter' ? state.filters.plant : state.filters.floor;
                if (prev && [...sel.options].some(o => o.value === prev)) sel.value = prev;
            }
        };
        populate('plantFilter', data.plants);
        populate('floorFilter', data.floors);
        // Also populate the modal selects
        populate('lineWerks', data.plants);
        populate('lineFloorId', data.floors);
    }

    async function loadLines() {
        const params = new URLSearchParams();
        if (state.filters.plant) params.set('plant', state.filters.plant);
        if (state.filters.floor) params.set('floor', state.filters.floor);
        const data = await api(`${params.toString() ? '?' + params : ''}`);
        state.lines = (Array.isArray(data) ? data : []).map(normalizeLine);
        render();
    }

    async function loadStats() {
        const [linesData, available] = await Promise.all([
            api(''),   // get lines (unfiltered if no params)
            api('/available-machines')
        ]);
        const lines = (Array.isArray(linesData) ? linesData : []).map(normalizeLine);
        const assigned = lines.reduce((sum, l) => sum + l.machineCount, 0);
        const totalMachines = assigned + (Array.isArray(available) ? available.length : 0);
        document.getElementById('total-lines').textContent = lines.length;
        document.getElementById('total-machines').textContent = totalMachines;
        document.getElementById('available-machines').textContent = available.length;
        document.getElementById('assigned-count').textContent = assigned;
    }

    // ========== Render ==========
    function render() {
        const grid = document.getElementById('grid-view');
        const list = document.getElementById('list-view');
        const empty = document.getElementById('empty-state');
        if (!state.lines.length) {
            grid.classList.add('hidden');
            list.classList.add('hidden');
            empty.classList.remove('hidden');
            return;
        }
        empty.classList.add('hidden');
        if (state.currentView === 'grid') {
            list.classList.add('hidden');
            grid.classList.remove('hidden');
            grid.innerHTML = state.lines.map((l, i) => gridCard(l, i)).join('');
        } else {
            grid.classList.add('hidden');
            list.classList.remove('hidden');
            const tbody = list.querySelector('#list-table-body');
            if (tbody) tbody.innerHTML = state.lines.map(rowTemplate).join('');
        }
    }

    function gridCard(line, index) {
        const count = line.machineCount;
        const activeClass = count > 0 ? 'bg-emerald-100 text-emerald-800' : 'bg-amber-100 text-amber-800';
        const dotColor = count > 0 ? 'bg-emerald-500' : 'bg-amber-500';
        return `
        <div class="group bg-white rounded-2xl shadow-sm border border-gray-100 overflow-hidden hover:shadow-lg hover:-translate-y-1 transition-all duration-300 animate-fade-in-up" style="animation-delay:${index * 0.05}s">
            <div class="h-1.5 bg-gradient-to-r from-indigo-400 to-purple-500"></div>
            <div class="p-6">
                <div class="flex justify-between items-start mb-3">
                    <div>
                        <h3 class="text-xl font-bold text-gray-800 group-hover:text-indigo-600 transition-colors">${esc(line.name)}</h3>
                        <p class="text-xs text-gray-400 mt-0.5">ID: ${line.id}</p>
                    </div>
                    <div class="flex gap-1 opacity-0 group-hover:opacity-100 transition-opacity">
                        <button onclick="ProductionLines.editLine(${line.id})" class="p-2 text-gray-400 hover:text-blue-600 hover:bg-blue-50 rounded-lg" title="Edit"><i class="fas fa-pencil"></i></button>
                        <button onclick="ProductionLines.deleteLine(${line.id})" class="p-2 text-gray-400 hover:text-red-600 hover:bg-red-50 rounded-lg" title="Delete"><i class="fas fa-trash"></i></button>
                    </div>
                </div>
                <div class="flex items-center gap-3 mb-4">
                    <span class="inline-flex items-center px-3 py-1 bg-indigo-50 text-indigo-700 rounded-full text-sm font-medium">
                        <i class="fas fa-microchip mr-1"></i> ${count} Machine${count !== 1 ? 's' : ''}
                    </span>
                    <span class="inline-flex items-center px-3 py-1 ${activeClass} rounded-full text-sm font-medium">
                        <span class="w-2 h-2 ${dotColor} rounded-full mr-1"></span> ${count > 0 ? 'Active' : 'Empty'}
                    </span>
                </div>
                <div class="flex gap-2 mt-6">
                    <button onclick="ProductionLines.openAssignModal(${line.id}, '${esc(line.name)}')" 
                        class="flex-1 py-2.5 bg-gradient-to-r from-emerald-500 to-teal-500 text-white rounded-xl font-medium hover:shadow-md hover:shadow-emerald-200 transition-all flex items-center justify-center gap-2">
                        <i class="fas fa-plus"></i> Assign
                    </button>
                    <button onclick="ProductionLines.viewDetails(${line.id})" 
                        class="py-2.5 px-4 bg-gray-100 text-gray-700 rounded-xl font-medium hover:bg-gray-200 transition-all">
                        <i class="fas fa-eye"></i>
                    </button>
                </div>
            </div>
        </div>`;
    }

    function rowTemplate(line) {
        const count = line.machineCount;
        const activeClass = count > 0 ? 'bg-emerald-100 text-emerald-800' : 'bg-amber-100 text-amber-800';
        return `
        <tr class="hover:bg-gray-50 transition-colors group">
            <td class="px-6 py-4 whitespace-nowrap">
                <div class="flex items-center">
                    <div class="w-10 h-10 rounded-lg bg-gradient-to-br from-indigo-400 to-purple-500 flex items-center justify-center text-white font-bold mr-3 shadow-sm">${esc(line.name.substring(0, 2).toUpperCase())}</div>
                    <div>
                        <div class="text-sm font-bold text-gray-900">${esc(line.name)}</div>
                        <div class="text-xs text-gray-400">ID: ${line.id}</div>
                    </div>
                </div>
            </td>
            <td class="px-6 py-4 whitespace-nowrap">
                <span class="px-2.5 py-1 bg-indigo-50 text-indigo-700 rounded-full text-xs font-semibold">${count} machine${count !== 1 ? 's' : ''}</span>
            </td>
            <td class="px-6 py-4 whitespace-nowrap">
                <span class="inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium ${activeClass}">${count > 0 ? 'Active' : 'Empty'}</span>
            </td>
            <td class="px-6 py-4 whitespace-nowrap text-right">
                <div class="flex justify-end gap-1 opacity-0 group-hover:opacity-100 transition-opacity">
                    <button onclick="ProductionLines.openAssignModal(${line.id}, '${esc(line.name)}')" class="p-2 text-emerald-600 hover:bg-emerald-50 rounded-lg"><i class="fas fa-plus"></i></button>
                    <button onclick="ProductionLines.viewDetails(${line.id})" class="p-2 text-violet-600 hover:bg-violet-50 rounded-lg"><i class="fas fa-eye"></i></button>
                    <button onclick="ProductionLines.editLine(${line.id})" class="p-2 text-blue-600 hover:bg-blue-50 rounded-lg"><i class="fas fa-pencil"></i></button>
                    <button onclick="ProductionLines.deleteLine(${line.id})" class="p-2 text-red-600 hover:bg-red-50 rounded-lg"><i class="fas fa-trash"></i></button>
                </div>
            </td>
        </tr>`;
    }

    // ========== Modal Helpers ==========
    function openModal(id) {
        const modal = document.getElementById(id);
        if (!modal) return;
        modal.classList.remove('hidden');
        document.body.style.overflow = 'hidden';
        document.addEventListener('keydown', trapFocus(modal));
    }

    function closeModal(id) {
        const modal = document.getElementById(id);
        if (!modal) return;
        modal.classList.add('hidden');
        document.body.style.overflow = '';
    }

    function trapFocus(modal) {
        const focusable = modal.querySelectorAll('button, [href], input, select, textarea, [tabindex]:not([tabindex="-1"])');
        const first = focusable[0], last = focusable[focusable.length - 1];
        return function (e) {
            if (e.key !== 'Tab') return;
            if (e.shiftKey && document.activeElement === first) { e.preventDefault(); last.focus(); }
            else if (!e.shiftKey && document.activeElement === last) { e.preventDefault(); first.focus(); }
        };
    }

    // ========== Actions ==========
    async function handleAddLine(e) {
        e.preventDefault();
        const name = document.getElementById('lineName')?.value.trim();
        const werks = document.getElementById('lineWerks')?.value.trim();
        const floor = document.getElementById('lineFloorId')?.value.trim();
        if (!name || !werks || !floor) return toast('All fields are required', 'warning');
        const btn = document.getElementById('btnCreateLine');
        btn.disabled = true; btn.innerHTML = '<i class="fas fa-spinner fa-spin mr-2"></i>Creating...';
        try {
            await api('', { method: 'POST', body: JSON.stringify({ lineName: name, werks, floorId: floor }) });
            closeModal('addLineModal');
            document.getElementById('addLineForm').reset();
            toast('Line created!', 'success');
            loadLines(); loadStats(); loadFilterOptions();
        } catch (err) { toast(err.message, 'error'); }
        finally { btn.disabled = false; btn.innerHTML = '<i class="fas fa-check"></i> Create Line'; }
    }

    async function openAssignModal(lineId, lineName) {
        state.activeLineId = lineId;
        document.getElementById('targetLineName').textContent = lineName;
        const machines = await api('/available-machines');
        const list = document.getElementById('availableMachinesList');
        if (!list) return;
        if (!machines.length) {
            list.innerHTML = '<div class="text-center py-10 text-gray-500"><i class="fas fa-check-circle text-3xl mb-2"></i><p>All machines are assigned</p></div>';
        } else {
            list.innerHTML = machines.map(m => {
                const mId = m.machineId ?? m.MachineId;
                return `<div class="flex items-center justify-between p-3 bg-gray-50 rounded-lg border border-gray-100 group hover:shadow-sm transition-shadow">
                    <div class="grid grid-cols-4 gap-4 flex-1 text-sm">
                        <span class="font-mono text-gray-500">#${mId}</span>
                        <span class="font-medium text-indigo-700">${esc(m.brandName ?? '-')}</span>
                        <span class="text-gray-600">${esc(m.machineTagNo ?? '-')}</span>
                        <span class="text-gray-500">${esc(m.typeName ?? '-')}</span>
                    </div>
                    <button onclick="ProductionLines.assignMachine(${mId})" class="ml-4 px-3 py-1.5 bg-emerald-500 text-white rounded-lg text-sm hover:bg-emerald-600 transition-colors"><i class="fas fa-plus"></i></button>
                </div>`;
            }).join('');
        }
        openModal('assignMachineModal');
    }

    async function assignMachine(machineId) {
        try {
            await api('/assign-machine', { method: 'POST', body: JSON.stringify({ lineId: state.activeLineId, machineId }) });
            toast('Machine assigned!', 'success');
            closeModal('assignMachineModal');
            loadLines(); loadStats();
        } catch (err) { toast(err.message, 'error'); }
    }

    async function viewDetails(lineId) {
        const data = await api(`/${lineId}`);
        const line = normalizeLine(data);
        document.getElementById('lineDetailsModalTitle').innerHTML = `<i class="fas fa-wave-square"></i> ${esc(line.name)}`;
        document.getElementById('detailsMachineCount').textContent = `${line.machineCount} machine${line.machineCount !== 1 ? 's' : ''} assigned`;
        document.getElementById('btnAssignFromDetails').onclick = () => {
            closeModal('lineDetailsModal');
            openAssignModal(line.id, line.name);
        };
        const container = document.getElementById('assignedMachinesList');
        if (!line.machines.length) {
            container.innerHTML = '<div class="col-span-2 text-center py-10 text-gray-500"><i class="fas fa-plug text-4xl mb-3"></i><p>No machines assigned</p></div>';
        } else {
            container.innerHTML = line.machines.map(m => `
                <div class="bg-white rounded-xl p-4 border border-gray-100 group hover:shadow-md transition-shadow">
                    <div class="flex items-start justify-between">
                        <div class="flex items-center gap-3">
                            <div class="w-10 h-10 bg-gradient-to-br from-violet-400 to-purple-500 rounded-lg flex items-center justify-center text-white shadow-sm">
                                <i class="fas fa-cog"></i>
                            </div>
                            <div>
                                <p class="font-bold text-gray-800">${esc(m.name)}</p>
                                <span class="text-xs text-gray-400">ID: ${m.id}</span>
                            </div>
                        </div>
                        <button onclick="ProductionLines.unassignMachine(${m.id})" class="text-red-400 hover:text-red-600 hover:bg-red-50 p-2 rounded-lg transition-colors"><i class="fas fa-unlink"></i></button>
                    </div>
                    <div class="grid grid-cols-2 gap-2 mt-3">
                        <div class="bg-violet-50 p-2 rounded-lg"><span class="text-xs text-violet-600 font-semibold">Brand</span><p class="text-sm font-medium truncate">${esc(m.brand || '-')}</p></div>
                        <div class="bg-blue-50 p-2 rounded-lg"><span class="text-xs text-blue-600 font-semibold">Type</span><p class="text-sm font-medium truncate">${esc(m.type || '-')}</p></div>
                        <div class="bg-amber-50 p-2 rounded-lg"><span class="text-xs text-amber-600 font-semibold">Tag No</span><p class="text-sm font-medium truncate">${esc(m.tag || '-')}</p></div>
                        <div class="bg-emerald-50 p-2 rounded-lg"><span class="text-xs text-emerald-600 font-semibold">Category</span><p class="text-sm font-medium truncate">${esc(m.category || '-')}</p></div>
                    </div>
                </div>`).join('');
        }
        openModal('lineDetailsModal');
    }

    async function unassignMachine(machineId) {
        if (!confirm('Remove this machine from the line?')) return;
        await api(`/unassign-machine/${machineId}`, { method: 'POST' });
        toast('Machine removed', 'success');
        // Refresh the open details modal or the line list
        if (!document.getElementById('lineDetailsModal').classList.contains('hidden')) {
            viewDetails(state.activeLineId); // re-fetch
        } else {
            loadLines(); loadStats();
        }
    }

    async function editLine(lineId) {
        const line = state.lines.find(l => l.id === lineId);
        if (!line) return;
        const newName = prompt('New line name (max 10 chars):', line.name);
        if (!newName || newName === line.name || newName.length > 10) return;
        await api(`/${lineId}`, { method: 'PUT', body: JSON.stringify({ lineId, lineName: newName }) });
        toast('Line updated', 'success');
        loadLines();
    }

    async function deleteLine(lineId) {
        const line = state.lines.find(l => l.id === lineId);
        if (!line) return;
        if (!confirm(`Delete line "${line.name}" and unassign all its machines?`)) return;
        // Unassign machines first if any
        if (line.machineCount > 0) {
            for (const m of line.machines) {
                await api(`/unassign-machine/${m.id}`, { method: 'POST' });
            }
        }
        await api(`/${lineId}`, { method: 'DELETE' });
        toast('Line deleted', 'success');
        loadLines(); loadStats();
    }

    // ========== Filter & View Toggle ==========
    function toggleView(view) {
        state.currentView = view;
        const btnGrid = document.getElementById('btn-grid'), btnList = document.getElementById('btn-list');
        const active = 'bg-gradient-to-r from-indigo-500 to-blue-500 text-white shadow-md';
        const inactive = 'text-gray-600 hover:bg-gray-100';
        if (view === 'grid') {
            btnGrid.className = `px-4 py-2 rounded-lg text-sm font-medium transition-all duration-300 ${active}`;
            btnList.className = `px-4 py-2 rounded-lg text-sm font-medium transition-all duration-300 ${inactive}`;
            btnGrid.setAttribute('aria-pressed', 'true'); btnList.setAttribute('aria-pressed', 'false');
        } else {
            btnList.className = `px-4 py-2 rounded-lg text-sm font-medium transition-all duration-300 ${active}`;
            btnGrid.className = `px-4 py-2 rounded-lg text-sm font-medium transition-all duration-300 ${inactive}`;
            btnList.setAttribute('aria-pressed', 'true'); btnGrid.setAttribute('aria-pressed', 'false');
        }
        render();
    }

    function applyFilters() {
        state.filters.plant = document.getElementById('plantFilter')?.value || '';
        state.filters.floor = document.getElementById('floorFilter')?.value || '';
        loadLines(); loadStats();
    }

    function clearFilters() {
        document.getElementById('plantFilter').value = '';
        document.getElementById('floorFilter').value = '';
        state.filters = { plant: '', floor: '' };
        loadLines(); loadStats();
    }

    // ========== Initialization ==========
    function init(options) {
        Object.assign(config, options);
        document.getElementById('addLineForm')?.addEventListener('submit', handleAddLine);
        loadFilterOptions();
        loadLines();
        loadStats();
    }

    // ========== Public API ==========
    window.ProductionLines = {
        init,
        toggleView,
        applyFilters,
        clearFilters,
        openModal,
        closeModal,
        openAssignModal,
        assignMachine,
        viewDetails,
        unassignMachine,
        editLine,
        deleteLine
    };
})();