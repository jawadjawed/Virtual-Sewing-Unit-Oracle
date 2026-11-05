

// State
const state = {
    view: 'grid',
    machines: [],
    lookups: { types: [], brands: [] },
    // pagination: { page: 1, pageSize: 10000, totalCount: 0, totalPages: 0, hasPrevious: false, hasNext: false },
    pagination: { page: 1, pageSize: 24, totalCount: 0, totalPages: 0, hasPrevious: false, hasNext: false },
    filters: { search: '', typeId: '', brandId: '' },
    editingId: null,
    deletingId: null,
    selectedMachine: null
};

const brandColors = [
    { bg: 'from-sky-500 to-cyan-500', shadow: 'shadow-sky-500/25' },
    { bg: 'from-violet-500 to-purple-600', shadow: 'shadow-violet-500/25' },
    { bg: 'from-emerald-500 to-teal-600', shadow: 'shadow-emerald-500/25' },
    { bg: 'from-amber-500 to-orange-600', shadow: 'shadow-amber-500/25' },
    { bg: 'from-rose-500 to-pink-600', shadow: 'shadow-rose-500/25' },
    { bg: 'from-blue-500 to-indigo-600', shadow: 'shadow-blue-500/25' },
    { bg: 'from-slate-500 to-slate-600', shadow: 'shadow-slate-500/25' }
];

// Initialize
document.addEventListener('DOMContentLoaded', () => {
    init();
});
function escapeHtml(str) {
    if (!str) return '';
    return str
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;')
        .replace(/'/g, '&#39;');
}
async function init() {
    await loadLookups();
    await loadMachines();
    setupEventListeners();
}
function debounce(func, wait) {
    let timeout;
    return function executedFunction(...args) {
        const later = () => {
            clearTimeout(timeout);
            func(...args);
        };
        clearTimeout(timeout);
        timeout = setTimeout(later, wait);
    };
}

// Real-time validation as user types
const validateTagRealtime = debounce(async (tagNo) => {
    if (!tagNo || tagNo.trim().length < 2) return;

    const machineId = document.getElementById('machineId')?.value;
    const excludeId = machineId ? parseInt(machineId) : null;

    try {
        const response = await fetch(`/api/machines/validate-tag?tagNo=${encodeURIComponent(tagNo)}${excludeId ? '&excludeId=' + excludeId : ''}`);
        const result = await response.json();

        const tagInput = document.getElementById('machineTagno');
        let feedbackDiv = document.getElementById('tagValidationFeedback');

        if (!feedbackDiv) {
            feedbackDiv = document.createElement('div');
            feedbackDiv.id = 'tagValidationFeedback';
            feedbackDiv.className = 'hidden mt-1';
            tagInput.parentNode.appendChild(feedbackDiv);
        }

        // Remove existing validation classes
        tagInput.classList.remove('border-rose-500', 'border-emerald-500');

        if (!result.valid) {
            tagInput.classList.add('border-rose-500');
            feedbackDiv.innerHTML = `
                <div class="flex items-center gap-2 text-rose-400 text-sm">
                    <i data-lucide="alert-circle" class="w-4 h-4"></i>
                    <span>${result.message}</span>
                </div>
            `;
            feedbackDiv.classList.remove('hidden');

            if (typeof lucide !== 'undefined') {
                lucide.createIcons();
            }

            return false;
        } else {
            tagInput.classList.add('border-emerald-500');
            feedbackDiv.innerHTML = `
                <div class="flex items-center gap-2 text-emerald-400 text-sm">
                    <i data-lucide="check-circle" class="w-4 h-4"></i>
                    <span>Tag number is available</span>
                </div>
            `;
            feedbackDiv.classList.remove('hidden');

            if (typeof lucide !== 'undefined') {
                lucide.createIcons();
            }

            return true;
        }
    } catch (error) {
        console.error('Validation error:', error);
    }
}, 500);

// Attach validation to input
document.addEventListener('DOMContentLoaded', function () {
    const tagInput = document.getElementById('machineTagno');
    if (tagInput) {
        tagInput.addEventListener('input', (e) => {
            validateTagRealtime(e.target.value);
        });

        tagInput.addEventListener('focus', function () {
            this.classList.remove('border-rose-500', 'border-emerald-500');
            const feedback = document.getElementById('tagValidationFeedback');
            if (feedback) feedback.classList.add('hidden');
        });
    }
});

function setupEventListeners() {
    const searchInput = document.getElementById('searchInput');

    // Search with debounce
    let timeout;
    searchInput.addEventListener('input', (e) => {
        clearTimeout(timeout);
        timeout = setTimeout(() => {
            const searchTerm = e.target.value.toLowerCase().trim();
            state.filters.search = searchTerm; // Store in state
            performSearch(searchTerm);
        }, 300);
    });

    document.getElementById('typeFilter').addEventListener('change', (e) => {
        state.filters.typeId = e.target.value;
        state.pagination.page = 1;
        // Re-apply search if search term exists
        const searchTerm = document.getElementById('searchInput').value.toLowerCase().trim();
        if (searchTerm) {
            performSearch(searchTerm); // This will now include the updated type filter
        } else {
            loadMachines();
        }
    });

    document.getElementById('brandFilter').addEventListener('change', (e) => {
        state.filters.brandId = e.target.value;
        state.pagination.page = 1;
        // Re-apply search if search term exists
        const searchTerm = document.getElementById('searchInput').value.toLowerCase().trim();
        if (searchTerm) {
            performSearch(searchTerm); // This will now include the updated brand filter
        } else {
            loadMachines();
        }
    });
}


async function performSearch(searchTerm) {
    if (!searchTerm) {
        // Reset to normal paged view
        state.filters.search = '';
        state.pagination.page = 1;
        await loadMachines();
        return;
    }

    showLoading(true);
    hideError();

    try {
        // Build query parameters including filters
        const params = new URLSearchParams({
            term: searchTerm,
            ...(state.filters.typeId && { typeId: state.filters.typeId }),
            ...(state.filters.brandId && { brandId: state.filters.brandId })
        });

        // Use the dedicated search endpoint for full search
        const response = await fetch(`/api/machines/search?${params}`);

        if (!response.ok) throw new Error(`HTTP ${response.status}`);

        const data = await response.json();

        // Update state with ALL search results (no pagination)
        state.machines = data.items.map(m => ({
            machineId: m.machineId || m.MachineId || m.id || m.Id,
            machineName: m.machineName || m.MachineName || m.name || m.Name,
            machineModel: m.machineModel || m.MachineModel || m.model || m.Model,
            machineTagno: m.machineTagno || m.MachineTagno || m.tagNo || m.TagNo || m.tagno || m.Tagno,
            machineCategory: m.machineCategory || m.MachineCategory || m.category || m.Category || 'MANUAL',
            typeId: m.typeId || m.TypeId || m.typeID || m.TypeID,
            typeName: m.typeName || m.TypeName || m.type || m.Type,
            brandId: m.brandId || m.BrandId || m.brandID || m.BrandID,
            brandName: m.brandName || m.BrandName || m.brand || m.Brand,
            currentLineId: m.currentLineId || m.CurrentLineId || m.lineId || m.LineId,
            currentLineName: m.currentLineName || m.CurrentLineName || m.lineName || m.LineName
        }));

        // Disable pagination for search results
        state.pagination = {
            page: 1,
            pageSize: state.machines.length, // Show all results
            totalCount: data.totalCount,
            totalPages: 1,
            hasPrevious: false,
            hasNext: false
        };

        updateStats();
        render();

        // Show feedback
        if (state.machines.length === 0) {
            showToast(`No machines found for "${searchTerm}"`, 'error');
        } else {
            showToast(`Found ${state.machines.length} machine(s)`, 'success');
        }

    } catch (err) {
        console.error('Search error:', err);
        showError(err.message);
    } finally {
        showLoading(false);
    }
}

async function loadLookups() {
    try {
        const [typesRes, brandsRes] = await Promise.all([
            fetch('/api/machine-types/lookup'),
            fetch('/api/machine-brands/lookup')
        ]);

        if (typesRes.ok) {
            state.lookups.types = await typesRes.json();
            populateSelect('typeFilter', state.lookups.types);
            populateSelect('typeId', state.lookups.types);
            document.getElementById('typesCount').textContent = state.lookups.types.length;
        }

        if (brandsRes.ok) {
            state.lookups.brands = await brandsRes.json();
            populateSelect('brandFilter', state.lookups.brands);
            populateSelect('brandId', state.lookups.brands);
            document.getElementById('brandsCount').textContent = state.lookups.brands.length;
        }
    } catch (err) {
        console.error('Load lookups error:', err);
    }
}


function populateSelect(id, items) {
    const select = document.getElementById(id);
    const isBrand = id === 'brandFilter' || id === 'brandId';

    select.innerHTML = `<option value="">${isBrand ? 'All Brands' : 'All Types'}</option>`;

    items.forEach(item => {
        const option = document.createElement('option');

        // Handle both camelCase from API and potential PascalCase
        const value = isBrand
            ? (item.brandId ?? item.BrandId)
            : (item.typeId ?? item.TypeId);

        const text = isBrand
            ? (item.brandName ?? item.BrandName)
            : (item.typeName ?? item.TypeName);

        option.value = value;
        option.textContent = text;
        select.appendChild(option);
    });
}


async function loadMachines() {
    showLoading(true);
    hideError();

    try {
        const params = new URLSearchParams({
            Page: state.pagination.page,           // PascalCase
            PageSize: state.pagination.pageSize,   // PascalCase
            ...(state.filters.search && { SearchTerm: state.filters.search }), // PascalCase!
            ...(state.filters.typeId && { TypeId: state.filters.typeId }),       // PascalCase!
            ...(state.filters.brandId && { BrandId: state.filters.brandId })     // PascalCase!
        });
        console.log('API URL with params:', `/api/machines?${params}`);
        const response = await fetch(`/api/machines?${params}`);
        if (!response.ok) throw new Error(`HTTP ${response.status}`);

        const data = await response.json();

        // DEBUG: Log the raw data to see what properties are coming
        console.log('Raw API response:', data);
        if (data.items && data.items.length > 0) {
            console.log('First item raw:', data.items[0]);
        }

        const items = data.Items || data.items || [];

        state.pagination = {
            page: data.Page || data.page || 1,
            pageSize: data.PageSize || data.pageSize || 12,
            totalCount: data.TotalCount || data.totalCount || 0,
            totalPages: data.TotalPages || data.totalPages || 0,
            hasPrevious: data.HasPrevious || data.hasPrevious || false,
            hasNext: data.HasNext || data.hasNext || false
        };

        state.machines = items.map(m => {
            // DEBUG: Log each item to see tagNo
            console.log('Mapping item:', m);

            return {
                machineId: m.machineId || m.MachineId || m.id || m.Id,
                machineName: m.machineName || m.MachineName || m.name || m.Name,
                machineModel: m.machineModel || m.MachineModel || m.model || m.Model,
                machineTagno: m.machineTagno || m.MachineTagno || m.tagNo || m.TagNo || m.tagno || m.Tagno || m.barcode || m.Barcode,
                machineCategory: m.machineCategory || m.MachineCategory || m.category || m.Category || 'MANUAL',
                typeId: m.typeId || m.TypeId || m.typeID || m.TypeID,
                typeName: m.typeName || m.TypeName || m.type || m.Type,
                brandId: m.brandId || m.BrandId || m.brandID || m.BrandID,
                brandName: m.brandName || m.BrandName || m.brand || m.Brand,
                currentLineId: m.currentLineId || m.CurrentLineId || m.lineId || m.LineId,
                currentLineName: m.currentLineName || m.CurrentLineName || m.lineName || m.LineName
            };
        });

        // DEBUG: Log mapped machines
        console.log('Mapped machines:', state.machines);

        updateStats();
        render();

    } catch (err) {
        console.error('Load machines error:', err);
        showError(err.message);
    } finally {
        showLoading(false);
    }
}
function updateStats() {
    document.getElementById('totalCount').textContent = state.pagination.totalCount;
    document.getElementById('pageCount').textContent = state.machines.length;
}
function render() {
    const gridView = document.getElementById('gridView');
    const listView = document.getElementById('listView');
    const emptyState = document.getElementById('emptyState');
    const pagination = document.getElementById('pagination');

    if (state.machines.length === 0) {
        gridView.classList.add('hidden');
        listView.classList.add('hidden');
        emptyState.classList.remove('hidden');
        pagination.classList.add('hidden');
        return;
    }

    emptyState.classList.add('hidden');
    pagination.classList.remove('hidden');

    if (state.view === 'grid') {
        gridView.classList.remove('hidden');
        listView.classList.add('hidden');
        renderGrid();
    } else {
        gridView.classList.add('hidden');
        listView.classList.remove('hidden');
        renderList();
    }

    renderPagination();

    // Refresh AOS and Lucide after all rendering is complete
    setTimeout(() => {
        if (typeof AOS !== 'undefined') {
            AOS.refresh();
        }
        if (typeof lucide !== 'undefined') {
            lucide.createIcons();
        }
    }, 100);
}
//function renderGrid() {
//    const container = document.getElementById('gridView');
//    container.innerHTML = state.machines.map((m, i) => {
//        const color = brandColors[(m.brandId || 0) % brandColors.length];
//        const isAuto = m.machineCategory === 'AUTO';

//        // Calculate staggered delay (0-300ms)
//        const delay = (i % 4) * 100;

//        //const lineBadge = m.currentLineId
//        //    ? `<span class="px-2 py-1 rounded-md bg-violet-500/20 text-violet-400 text-xs font-medium border border-violet-500/30 flex items-center gap-1">
//        //         <i data-lucide="map-pin" class="w-3 h-3"></i>${m.currentLineName || 'Line ' + m.currentLineId}
//        //       </span>`
//        //    : `<span class="px-2 py-1 rounded-md bg-slate-700/50 text-slate-400 text-xs font-medium border border-slate-600 flex items-center gap-1">
//        //         <i data-lucide="circle-off" class="w-3 h-3"></i>Unassigned
//        //       </span>`;
//        let lineBadge = '';
//        if (m.currentLineName) {
//            lineBadge = `<span class="px-2 py-1 rounded-md bg-violet-500/20 text-violet-400 text-xs font-medium border border-violet-500/30 flex items-center gap-1">
//                   <i data-lucide="map-pin" class="w-3 h-3"></i>${escapeHtml(m.currentLineName)}
//                 </span>`;
//        } else if (m.currentLineId) {
//            lineBadge = `<span class="px-2 py-1 rounded-md bg-violet-500/20 text-violet-400 text-xs font-medium border border-violet-500/30 flex items-center gap-1">
//                   <i data-lucide="map-pin" class="w-3 h-3"></i>Line ${m.currentLineId}
//                 </span>`;
//        } else {
//            lineBadge = `<span class="px-2 py-1 rounded-md bg-slate-700/50 text-slate-400 text-xs font-medium border border-slate-600 flex items-center gap-1">
//                   <i data-lucide="circle-off" class="w-3 h-3"></i>Unassigned
//                 </span>`;
//        }

//        return `
//        <div class="glass-card rounded-2xl overflow-hidden card-hover" data-aos="fade-up" data-aos-delay="${delay}">
//            <div class="h-36 bg-gradient-to-br from-slate-800 to-slate-900 relative overflow-hidden">
//                <div class="absolute top-3 right-3">
//                    <span class="px-2 py-1 rounded-full text-xs font-bold ${isAuto ? 'bg-emerald-500/20 text-emerald-400' : 'bg-sky-500/20 text-sky-400'} border border-current border-opacity-30">
//                        ${m.machineCategory}
//                    </span>
//                </div>
//                <div class="absolute inset-0 flex items-center justify-center">
//                    <div class="w-16 h-16 rounded-2xl bg-gradient-to-br ${color.bg} flex items-center justify-center text-white text-2xl font-bold shadow-lg ${color.shadow}">
//                        ${(m.brandName || '?').charAt(0)}
//                    </div>
//                </div>
//                <div class="absolute bottom-3 left-3 right-3 flex justify-between text-xs">
//                    <span class="px-2 py-1 rounded bg-slate-900/80 text-slate-300 border border-slate-700">${m.brandName || 'Unknown'}</span>
//                    <span class="px-2 py-1 rounded bg-sky-500/20 text-sky-400 border border-sky-500/30">${m.typeName || 'Unknown'}</span>
//                </div>
//            </div>
//            <div class="p-4">
//                <h3 class="text-base font-bold text-white mb-1 truncate" title="${m.machineName || '-'}">${m.machineName || m.machineTagno || '-'}</h3>
//                <p class="text-slate-500 text-xs font-mono mb-3">ID: ${m.machineId}</p>
                
//                <div class="space-y-1 mb-3 text-xs text-slate-400">
//                    <div class="flex items-center gap-2">
//                        <i data-lucide="hash" class="w-4 h-4 text-slate-600"></i>
//                        <span class="truncate">${m.machineModel || '-'}</span>
//                    </div>
//                    <div class="flex items-center gap-2">
//                        <i data-lucide="tag" class="w-4 h-4 text-slate-600"></i>
//                        <span class="truncate">${m.machineTagno || '-'}</span>
//                    </div>
//                    <div class="flex items-center gap-2 pt-1 border-t border-slate-700/50 mt-1">
//                        <i data-lucide="factory" class="w-4 h-4 text-violet-400"></i>
//                        ${lineBadge}
//                    </div>
//                </div>
                
//                <div class="flex gap-2">
//                    <button onclick="editMachine(${m.machineId})" class="flex-1 py-2 bg-slate-800 hover:bg-sky-600 border border-slate-700 hover:border-sky-500 rounded-lg text-slate-300 hover:text-white text-xs font-medium transition-all flex items-center justify-center gap-1">
//                        <i data-lucide="pencil" class="w-3 h-3"></i>Edit
//                    </button>
//                    <button onclick="showCard(${m.machineId})" class="w-8 h-8 bg-slate-800 hover:bg-emerald-600 border border-slate-700 hover:border-emerald-500 rounded-lg text-slate-400 hover:text-white transition-all flex items-center justify-center" title="View">
//                        <i data-lucide="credit-card" class="w-4 h-4"></i>
//                    </button>
//                    <button onclick="confirmDelete(${m.machineId}, '${escapeString(m.machineName)}')" class="w-8 h-8 bg-slate-800 hover:bg-rose-600 border border-slate-700 hover:border-rose-500 rounded-lg text-slate-400 hover:text-white transition-all flex items-center justify-center" title="Delete">
//                        <i data-lucide="trash-2" class="w-4 h-4"></i>
//                    </button>
//                </div>
//            </div>
//        </div>
//    `}).join('');

//    // Refresh AOS to detect new elements and initialize Lucide icons
//    if (typeof AOS !== 'undefined') {
//        AOS.refresh();
//    }
//    if (typeof lucide !== 'undefined') {
//        lucide.createIcons();
//    }
//}
function renderGrid() {
    const container = document.getElementById('gridView');
    container.innerHTML = state.machines.map((m, i) => {
        const color = brandColors[(m.brandId || 0) % brandColors.length];
        const isAuto = m.machineCategory === 'AUTO';
        const delay = (i % 4) * 100;

        //let lineBadge = '';
        //if (m.currentLineName) {
        //    lineBadge = `<span class="px-2 py-1 rounded-md bg-violet-500/20 text-violet-400 text-xs font-medium border border-violet-500/30 flex items-center gap-1">
        //                   <i data-lucide="map-pin" class="w-3 h-3"></i>${escapeHtml(m.currentLineName)}
        //                 </span>`;
        //} else if (m.currentLineId) {
        //    lineBadge = `<span class="px-2 py-1 rounded-md bg-violet-500/20 text-violet-400 text-xs font-medium border border-violet-500/30 flex items-center gap-1">
        //                   <i data-lucide="map-pin" class="w-3 h-3"></i>Line ${m.currentLineId}
        //                 </span>`;
        //} else {
        //    lineBadge = `<span class="px-2 py-1 rounded-md bg-slate-700/50 text-slate-400 text-xs font-medium border border-slate-600 flex items-center gap-1">
        //                   <i data-lucide="circle-off" class="w-3 h-3"></i>Unassigned
        //                 </span>`;
        //}
        let lineBadge = '';
        if (m.currentLineName && m.currentLineName.trim() !== '') {
            lineBadge = `<span class="px-2 py-1 rounded-md bg-violet-500/20 text-violet-400 text-xs font-medium border border-violet-500/30 flex items-center gap-1">
                   <i data-lucide="map-pin" class="w-3 h-3"></i>${escapeHtml(m.currentLineName)}
                 </span>`;
        } else {
            lineBadge = `<span class="px-2 py-1 rounded-md bg-slate-700/50 text-slate-400 text-xs font-medium border border-slate-600 flex items-center gap-1">
                   <i data-lucide="circle-off" class="w-3 h-3"></i>    
                 </span>`;
        }


        return `
        <div class="glass-card rounded-2xl overflow-hidden card-hover" data-aos="fade-up" data-aos-delay="${delay}">
            <div class="h-36 bg-gradient-to-br from-slate-800 to-slate-900 relative overflow-hidden">
                <div class="absolute top-3 right-3">
                    <span class="px-2 py-1 rounded-full text-xs font-bold ${isAuto ? 'bg-emerald-500/20 text-emerald-400' : 'bg-sky-500/20 text-sky-400'} border border-current border-opacity-30">
                        ${m.machineCategory}
                    </span>
                </div>
                <div class="absolute inset-0 flex items-center justify-center">
                    <div class="w-16 h-16 rounded-2xl bg-gradient-to-br ${color.bg} flex items-center justify-center text-white text-2xl font-bold shadow-lg ${color.shadow}">
                        ${(m.brandName || '?').charAt(0)}
                    </div>
                </div>
                <div class="absolute bottom-3 left-3 right-3 flex justify-between text-xs">
                    <span class="px-2 py-1 rounded bg-slate-900/80 text-slate-300 border border-slate-700">${m.brandName || 'Unknown'}</span>
                    <span class="px-2 py-1 rounded bg-sky-500/20 text-sky-400 border border-sky-500/30">${m.typeName || 'Unknown'}</span>
                </div>
            </div>
            <div class="p-4">
                <h3 class="text-base font-bold text-white mb-1 truncate" title="${m.machineName || '-'}">${m.machineName || m.machineTagno || '-'}</h3>
                <p class="text-slate-500 text-xs font-mono mb-3">ID: ${m.machineId}</p>
                
                <div class="space-y-1 mb-3 text-xs text-slate-400">
                    <div class="flex items-center gap-2">
                        <i data-lucide="hash" class="w-4 h-4 text-slate-600"></i>
                        <span class="truncate">${m.machineModel || '-'}</span>
                    </div>
                    <div class="flex items-center gap-2">
                        <i data-lucide="tag" class="w-4 h-4 text-slate-600"></i>
                        <span class="truncate">${m.machineTagno || '-'}</span>
                    </div>
                    <div class="flex items-center gap-2 pt-1 border-t border-slate-700/50 mt-1">
                        <i data-lucide="factory" class="w-4 h-4 text-violet-400"></i>
                        ${lineBadge}
                    </div>
                </div>
                
                <div class="flex gap-2">
                    <button onclick="editMachine(${m.machineId})" class="flex-1 py-2 bg-slate-800 hover:bg-sky-600 border border-slate-700 hover:border-sky-500 rounded-lg text-slate-300 hover:text-white text-xs font-medium transition-all flex items-center justify-center gap-1">
                        <i data-lucide="pencil" class="w-3 h-3"></i>Edit
                    </button>
                    <button onclick="showCard(${m.machineId})" class="w-8 h-8 bg-slate-800 hover:bg-emerald-600 border border-slate-700 hover:border-emerald-500 rounded-lg text-slate-400 hover:text-white transition-all flex items-center justify-center" title="View">
                        <i data-lucide="credit-card" class="w-4 h-4"></i>
                    </button>
                    <button onclick="confirmDelete(${m.machineId}, '${escapeString(m.machineName)}')" class="w-8 h-8 bg-slate-800 hover:bg-rose-600 border border-slate-700 hover:border-rose-500 rounded-lg text-slate-400 hover:text-white transition-all flex items-center justify-center" title="Delete">
                        <i data-lucide="trash-2" class="w-4 h-4"></i>
                    </button>
                </div>
            </div>
        </div>
    `}).join('');

    if (typeof AOS !== 'undefined') AOS.refresh();
    if (typeof lucide !== 'undefined') lucide.createIcons();
}
//function renderList() {
//    const tbody = document.getElementById('listTableBody');
//    tbody.innerHTML = state.machines.map(m => {
//        const color = brandColors[(m.brandId || 0) % brandColors.length];
//        const isAuto = m.machineCategory === 'AUTO';

//        // Line cell content with Lucide
//        //const lineCell = m.currentLineId
//        //    ? `<div class="flex items-center gap-2">
//        //         <div class="w-2 h-2 rounded-full bg-violet-400"></div>
//        //         <span class="text-white text-sm">${m.currentLineName || 'Line ' + m.currentLineId}</span>
//        //       </div>`
//        //    : `<div class="flex items-center gap-2">
//        //         <div class="w-2 h-2 rounded-full bg-slate-600"></div>
//        //         <span class="text-slate-500 text-sm">Unassigned</span>
//        //       </div>`;
//        let lineDisplay = '';
//        if (m.currentLineName) {
//            lineDisplay = `<div class="flex items-center gap-2">
//                     <div class="w-2 h-2 rounded-full bg-violet-400"></div>
//                     <span class="text-white text-sm">${escapeHtml(m.currentLineName)}</span>
//                   </div>`;
//        } else if (m.currentLineId) {
//            lineDisplay = `<div class="flex items-center gap-2">
//                     <div class="w-2 h-2 rounded-full bg-violet-400"></div>
//                     <span class="text-white text-sm">Line ${m.currentLineId}</span>
//                   </div>`;
//        } else {
//            lineDisplay = `<div class="flex items-center gap-2">
//                     <div class="w-2 h-2 rounded-full bg-slate-600"></div>
//                     <span class="text-slate-500 text-sm">Unassigned</span>
//                   </div>`;
//        }
//        const lineCell = lineDisplay;

//        return `
//        <tr class="hover:bg-slate-800/30 transition-colors group">
//            <td class="py-3 px-6">
//                <div class="flex items-center gap-3">
//                    <div class="w-10 h-10 rounded-lg bg-gradient-to-br ${color.bg} flex items-center justify-center text-white font-bold text-sm shadow-lg">
//                        ${(m.brandName || '?').charAt(0)}
//                    </div>
//                    <div>
//                        <div class="font-bold text-white text-sm">${m.machineName || m.machineTagno || '-'}</div>
//                        <div class="text-xs text-slate-500 font-mono">ID: ${m.machineId}</div>
//                    </div>
//                </div>
//            </td>
//            <td class="py-3 px-6 text-xs text-slate-400">
//                <div class="flex items-center gap-2">
//                    <i data-lucide="hash" class="w-3 h-3"></i>
//                    <span>Model: ${m.machineModel || '-'}</span>
//                </div>
//                <div class="flex items-center gap-2">
//                    <i data-lucide="tag" class="w-3 h-3"></i>
//                    <span>Tag: ${m.machineTagno || '-'}</span>
//                </div>
//            </td>
//            <td class="py-3 px-6">
//                <span class="px-2 py-1 rounded-full text-xs font-medium bg-sky-500/10 text-sky-400 border border-sky-500/20">${m.typeName || 'Unknown'}</span>
//            </td>
//            <td class="py-3 px-6">
//                <span class="px-2 py-1 rounded-full text-xs font-medium bg-violet-500/10 text-violet-400 border border-violet-500/20">${m.brandName || 'Unknown'}</span>
//            </td>
//            <td class="py-3 px-6">
//                <span class="px-2 py-1 rounded-full text-xs font-medium ${isAuto ? 'bg-emerald-500/10 text-emerald-400' : 'bg-amber-500/10 text-amber-400'} border border-current border-opacity-20">${m.machineCategory}</span>
//            </td>
//            <td class="py-3 px-6">${lineCell}</td>
//            <td class="py-3 px-6 text-right">
//                <div class="flex items-center justify-end gap-1 opacity-0 group-hover:opacity-100 transition-opacity">
//                    <button onclick="editMachine(${m.machineId})" class="w-8 h-8 rounded bg-slate-800 hover:bg-sky-600 text-slate-400 hover:text-white transition-all flex items-center justify-center" title="Edit">
//                        <i data-lucide="pencil" class="w-4 h-4"></i>
//                    </button>
//                    <button onclick="showCard(${m.machineId})" class="w-8 h-8 rounded bg-slate-800 hover:bg-emerald-600 text-slate-400 hover:text-white transition-all flex items-center justify-center" title="View">
//                        <i data-lucide="credit-card" class="w-4 h-4"></i>
//                    </button>
//                    <button onclick="confirmDelete(${m.machineId}, '${escapeString(m.machineName)}')" class="w-8 h-8 rounded bg-slate-800 hover:bg-rose-600 text-slate-400 hover:text-white transition-all flex items-center justify-center" title="Delete">
//                        <i data-lucide="trash-2" class="w-4 h-4"></i>
//                    </button>
//                </div>
//            </td>
//        </tr>
//    `}).join('');

//    // Initialize Lucide icons after rendering
//    if (typeof lucide !== 'undefined') {
//        lucide.createIcons();
//    }
//}
function renderList() {
    const tbody = document.getElementById('listTableBody');
    tbody.innerHTML = state.machines.map(m => {
        const color = brandColors[(m.brandId || 0) % brandColors.length];
        const isAuto = m.machineCategory === 'AUTO';

        //let lineDisplay = '';
        //if (m.currentLineName) {
        //    lineDisplay = `<div class="flex items-center gap-2">
        //                     <div class="w-2 h-2 rounded-full bg-violet-400"></div>
        //                     <span class="text-white text-sm">${escapeHtml(m.currentLineName)}</span>
        //                   </div>`;
        //} else if (m.currentLineId) {
        //    lineDisplay = `<div class="flex items-center gap-2">
        //                     <div class="w-2 h-2 rounded-full bg-violet-400"></div>
        //                     <span class="text-white text-sm">Line ${m.currentLineId}</span>
        //                   </div>`;
        //} else {
        //    lineDisplay = `<div class="flex items-center gap-2">
        //                     <div class="w-2 h-2 rounded-full bg-slate-600"></div>
        //                     <span class="text-slate-500 text-sm">Unassigned</span>
        //                   </div>`;
        //}
        let lineDisplay = '';
        if (m.currentLineName && m.currentLineName.trim() !== '') {
            lineDisplay = `<div class="flex items-center gap-2">
                     <div class="w-2 h-2 rounded-full bg-violet-400"></div>
                     <span class="text-white text-sm">${escapeHtml(m.currentLineName)}</span>
                   </div>`;
        } else {
            lineDisplay = `<div class="flex items-center gap-2">
                     <div class="w-2 h-2 rounded-full bg-slate-600"></div>
                     <span class="text-slate-500 text-sm">Unassigned</span>
                   </div>`;
        }
        const lineCell = lineDisplay;

        return `
        <tr class="hover:bg-slate-800/30 transition-colors group">
            <td class="py-3 px-6">
                <div class="flex items-center gap-3">
                    <div class="w-10 h-10 rounded-lg bg-gradient-to-br ${color.bg} flex items-center justify-center text-white font-bold text-sm shadow-lg">
                        ${(m.brandName || '?').charAt(0)}
                    </div>
                    <div>
                        <div class="font-bold text-white text-sm">${m.machineName || m.machineTagno || '-'}</div>
                        <div class="text-xs text-slate-500 font-mono">ID: ${m.machineId}</div>
                    </div>
                </div>
            </td>
            <td class="py-3 px-6 text-xs text-slate-400">
                <div class="flex items-center gap-2">
                    <i data-lucide="hash" class="w-3 h-3"></i>
                    <span>Model: ${m.machineModel || '-'}</span>
                </div>
                <div class="flex items-center gap-2">
                    <i data-lucide="tag" class="w-3 h-3"></i>
                    <span>Tag: ${m.machineTagno || '-'}</span>
                </div>
            </td>
            <td class="py-3 px-6">
                <span class="px-2 py-1 rounded-full text-xs font-medium bg-sky-500/10 text-sky-400 border border-sky-500/20">${m.typeName || 'Unknown'}</span>
            </td>
            <td class="py-3 px-6">
                <span class="px-2 py-1 rounded-full text-xs font-medium bg-violet-500/10 text-violet-400 border border-violet-500/20">${m.brandName || 'Unknown'}</span>
            </td>
            <td class="py-3 px-6">
                <span class="px-2 py-1 rounded-full text-xs font-medium ${isAuto ? 'bg-emerald-500/10 text-emerald-400' : 'bg-amber-500/10 text-amber-400'} border border-current border-opacity-20">${m.machineCategory}</span>
            </td>
            <td class="py-3 px-6">${lineDisplay}</td>
            <td class="py-3 px-6 text-right">
                <div class="flex items-center justify-end gap-1 opacity-0 group-hover:opacity-100 transition-opacity">
                    <button onclick="editMachine(${m.machineId})" class="w-8 h-8 rounded bg-slate-800 hover:bg-sky-600 text-slate-400 hover:text-white transition-all flex items-center justify-center" title="Edit">
                        <i data-lucide="pencil" class="w-4 h-4"></i>
                    </button>
                    <button onclick="showCard(${m.machineId})" class="w-8 h-8 rounded bg-slate-800 hover:bg-emerald-600 text-slate-400 hover:text-white transition-all flex items-center justify-center" title="View">
                        <i data-lucide="credit-card" class="w-4 h-4"></i>
                    </button>
                    <button onclick="confirmDelete(${m.machineId}, '${escapeString(m.machineName)}')" class="w-8 h-8 rounded bg-slate-800 hover:bg-rose-600 text-slate-400 hover:text-white transition-all flex items-center justify-center" title="Delete">
                        <i data-lucide="trash-2" class="w-4 h-4"></i>
                    </button>
                </div>
            </td>
         </tr>
    `}).join('');

    if (typeof lucide !== 'undefined') lucide.createIcons();
}
function renderPagination() {
    const start = ((state.pagination.page - 1) * state.pagination.pageSize) + 1;
    const end = Math.min(state.pagination.page * state.pagination.pageSize, state.pagination.totalCount);

    document.getElementById('paginationStart').textContent = start;
    document.getElementById('paginationEnd').textContent = end;
    document.getElementById('paginationTotal').textContent = state.pagination.totalCount;

    let pages = [];
    const maxVisible = 5;
    let startPage = Math.max(1, state.pagination.page - Math.floor(maxVisible / 2));
    let endPage = Math.min(state.pagination.totalPages, startPage + maxVisible - 1);
    if (endPage - startPage < maxVisible - 1) startPage = Math.max(1, endPage - maxVisible + 1);
    for (let i = startPage; i <= endPage; i++) pages.push(i);

    document.getElementById('paginationControls').innerHTML = `
        <button onclick="goToPage(${state.pagination.page - 1})" class="w-9 h-9 rounded-lg ${!state.pagination.hasPrevious ? 'bg-slate-800/50 text-slate-600 cursor-not-allowed' : 'bg-slate-800 hover:bg-sky-600 text-slate-300 hover:text-white'} transition-all flex items-center justify-center text-sm" ${!state.pagination.hasPrevious ? 'disabled' : ''}>
            <i data-lucide="chevron-left" class="w-4 h-4"></i>
        </button>
        ${pages.map(p => `<button onclick="goToPage(${p})" class="w-9 h-9 rounded-lg font-medium text-sm transition-all ${p === state.pagination.page ? 'bg-gradient-to-r from-sky-600 to-sky-500 text-white shadow-lg' : 'bg-slate-800 hover:bg-slate-700 text-slate-300 hover:text-white'}">${p}</button>`).join('')}
        <button onclick="goToPage(${state.pagination.page + 1})" class="w-9 h-9 rounded-lg ${!state.pagination.hasNext ? 'bg-slate-800/50 text-slate-600 cursor-not-allowed' : 'bg-slate-800 hover:bg-sky-600 text-slate-300 hover:text-white'} transition-all flex items-center justify-center text-sm" ${!state.pagination.hasNext ? 'disabled' : ''}>
            <i data-lucide="chevron-right" class="w-4 h-4"></i>
        </button>
    `;

    // Initialize Lucide icons after rendering
    if (typeof lucide !== 'undefined') {
        lucide.createIcons();
    }
}
// Actions
function toggleView() {
    state.view = state.view === 'grid' ? 'list' : 'grid';
    const btn = document.getElementById('viewToggleBtn');
    const icon = state.view === 'grid' ? 'fa-th-large' : 'fa-list';
    const text = state.view === 'grid' ? 'Grid' : 'List';
    btn.innerHTML = `<i class="fas ${icon} text-sky-400"></i><span class="text-slate-300">${text}</span>`;
    render();
}

function goToPage(page) {
    if (page < 1 || page > state.pagination.totalPages) return;
    state.pagination.page = page;
    loadMachines();
    window.scrollTo({ top: 0, behavior: 'smooth' });
}


function resetFilters() {
    state.filters = { search: '', typeId: '', brandId: '' };
    state.pagination.page = 1;
    document.getElementById('searchInput').value = '';
    document.getElementById('typeFilter').value = '';
    document.getElementById('brandFilter').value = '';
    loadMachines(); // This will load normal paged results
    showToast('Filters reset', 'info');
}
// Modal Functions - FIXED
function openAddModal() {
    state.editingId = null;
    document.getElementById('machineForm').reset();
    document.getElementById('machineId').value = '';
    document.getElementById('modalTitle').textContent = 'Add Machine';
    document.getElementById('saveBtnText').textContent = 'Save';
    document.querySelector('input[name="machineCategory"][value="MANUAL"]').checked = true;

    const modal = document.getElementById('machineModal');
    const backdrop = document.getElementById('machineModalBackdrop');
    const content = document.getElementById('machineModalContent');

    modal.classList.remove('hidden');

    // Force reflow
    void modal.offsetWidth;

    // Animate in
    backdrop.classList.remove('opacity-0');
    content.classList.remove('scale-95', 'opacity-0');
    content.classList.add('scale-100', 'opacity-100');

    document.body.style.overflow = 'hidden';
}

function editMachine(id) {
    const machine = state.machines.find(m => m.machineId === id);
    if (!machine) return;

    state.editingId = id;
    document.getElementById('machineId').value = id;
    document.getElementById('machineName').value = machine.machineName || '';
    document.getElementById('machineModel').value = machine.machineModel || '';
    document.getElementById('machineTagno').value = machine.machineTagno || '';
    document.getElementById('typeId').value = machine.typeId || '';
    document.getElementById('brandId').value = machine.brandId || '';

    const catRadio = document.querySelector(`input[name="machineCategory"][value="${machine.machineCategory || 'MANUAL'}"]`);
    if (catRadio) catRadio.checked = true;

    document.getElementById('modalTitle').textContent = 'Edit Machine';
    document.getElementById('saveBtnText').textContent = 'Update';

    const modal = document.getElementById('machineModal');
    const backdrop = document.getElementById('machineModalBackdrop');
    const content = document.getElementById('machineModalContent');

    modal.classList.remove('hidden');
    void modal.offsetWidth;

    backdrop.classList.remove('opacity-0');
    content.classList.remove('scale-95', 'opacity-0');
    content.classList.add('scale-100', 'opacity-100');

    document.body.style.overflow = 'hidden';
}
function closeModal() {
    const modal = document.getElementById('machineModal');
    const backdrop = document.getElementById('machineModalBackdrop');
    const content = document.getElementById('machineModalContent');

    // Animate out
    backdrop.classList.add('opacity-0');
    content.classList.remove('scale-100', 'opacity-100');
    content.classList.add('scale-95', 'opacity-0');

    setTimeout(() => {
        modal.classList.add('hidden');
        document.body.style.overflow = '';
    }, 300);
}


async function saveMachine() {
    const tagNo = document.getElementById('machineTagno').value;
    const machineName = document.getElementById('machineName').value;

    if (!machineName || !tagNo) {
        showToast('Please fill in all required fields', 'error');
        return;
    }

    // CRITICAL FIX: Check if tag is already marked as invalid (from real-time validation)
    const tagInput = document.getElementById('machineTagno');
    if (tagInput.classList.contains('border-rose-500')) {
        showToast('Machine Tag No already exists. Please use a different tag.', 'error');
        tagInput.focus();
        return; // STOP - Don't save
    }

    // Also check via API before saving (double-check)
    const machineId = document.getElementById('machineId').value;
    const excludeId = machineId ? parseInt(machineId) : null;

    try {
        const checkResponse = await fetch(`/api/machines/validate-tag?tagNo=${encodeURIComponent(tagNo)}${excludeId ? '&excludeId=' + excludeId : ''}`);
        const checkResult = await checkResponse.json();

        if (!checkResult.valid) {
            showToast(checkResult.message || 'Machine Tag No already exists', 'error');
            tagInput.classList.add('border-rose-500');
            tagInput.focus();
            return; // STOP - Don't save
        }
    } catch (error) {
        console.error('Pre-save validation error:', error);
        // Continue anyway or stop? Let's stop to be safe
        showToast('Validation failed. Please try again.', 'error');
        return;
    }

    const isEdit = !!machineId;

    const data = {
        machineName: machineName,
        typeId: parseInt(document.getElementById('typeId').value),
        brandId: parseInt(document.getElementById('brandId').value),
        machineCategory: document.querySelector('input[name="machineCategory"]:checked')?.value || 'MANUAL',
        machineModel: document.getElementById('machineModel').value || '',
        machineTagno: tagNo
    };

    if (isEdit) {
        data.machineId = parseInt(machineId);
    }

    const saveBtn = document.getElementById('saveBtn');
    const saveSpinner = document.getElementById('saveSpinner');
    const saveBtnText = document.getElementById('saveBtnText');

    saveBtn.disabled = true;
    saveSpinner.classList.remove('hidden');
    saveBtnText.textContent = 'Saving...';

    try {
        const url = isEdit ? `/api/machines/${machineId}` : '/api/machines';
        const method = isEdit ? 'PUT' : 'POST';

        const response = await fetch(url, {
            method: method,
            headers: {
                'Content-Type': 'application/json',
            },
            body: JSON.stringify(data)
        });

        // Handle 409 Conflict - Duplicate Tag (fallback)
        if (response.status === 409) {
            const error = await response.json();
            showToast(error.message || 'Machine Tag No already exists', 'error');
            tagInput.classList.add('border-rose-500');
            tagInput.focus();

            // Reset button state
            saveBtn.disabled = false;
            saveSpinner.classList.add('hidden');
            saveBtnText.textContent = isEdit ? 'Update' : 'Save';
            return; // STOP here
        }

        if (!response.ok) {
            const error = await response.json();
            throw new Error(error.error || 'Failed to save machine');
        }

        showToast(isEdit ? 'Machine updated successfully' : 'Machine created successfully', 'success');
        closeModal();
        loadMachines();

    } catch (error) {
        console.error('Error saving machine:', error);
        showToast(error.message || 'Failed to save machine', 'error');
    } finally {
        saveBtn.disabled = false;
        saveSpinner.classList.add('hidden');
        saveBtnText.textContent = isEdit ? 'Update' : 'Save';
    }
}
function confirmDelete(id, name) {
    state.deletingId = id;
    document.getElementById('deleteMachineName').textContent = name || 'this machine';

    const modal = document.getElementById('deleteModal');
    const backdrop = document.getElementById('deleteModalBackdrop');
    const content = document.getElementById('deleteModalContent');

    modal.classList.remove('hidden');
    void modal.offsetWidth;

    backdrop.classList.remove('opacity-0');
    content.classList.remove('scale-95', 'opacity-0');
    content.classList.add('scale-100', 'opacity-100');

    document.body.style.overflow = 'hidden';
}
function closeDeleteModal() {
    const modal = document.getElementById('deleteModal');
    const backdrop = document.getElementById('deleteModalBackdrop');
    const content = document.getElementById('deleteModalContent');

    backdrop.classList.add('opacity-0');
    content.classList.remove('scale-100', 'opacity-100');
    content.classList.add('scale-95', 'opacity-0');

    setTimeout(() => {
        modal.classList.add('hidden');
        document.body.style.overflow = '';
    }, 300);
}
async function deleteMachine() {
    if (!state.deletingId) return;

    const btn = document.getElementById('deleteBtn');
    const spinner = document.getElementById('deleteSpinner');
    const btnText = document.getElementById('deleteBtnText');

    btn.disabled = true;
    spinner.classList.remove('hidden');
    btnText.textContent = 'Deleting...';

    try {
        const response = await fetch(`/api/machines/${state.deletingId}`, { method: 'DELETE' });
        if (!response.ok) throw new Error('Delete failed');

        closeDeleteModal();
        showToast('Deleted successfully', 'success');
        await loadMachines();

    } catch (err) {
        showToast(err.message, 'error');
    } finally {
        btn.disabled = false;
        spinner.classList.add('hidden');
        btnText.textContent = 'Delete';
        state.deletingId = null;
    }
}
function showCard(id) {
    const machine = state.machines.find(m => m.machineId === id);
    if (!machine) return;

    // DEBUG: Log the machine data
    console.log('showCard - machine data:', machine);
    console.log('machineTagno value:', machine.machineTagno);

    state.selectedMachine = machine;
    const color = brandColors[(machine.brandId || 0) % brandColors.length];

    // Compact avatar
    const avatar = document.getElementById('cardBrandAvatar');
    avatar.className = `w-8 h-8 rounded bg-gradient-to-br ${color.bg} flex items-center justify-center text-white text-sm font-bold shadow-sm`;
    avatar.textContent = (machine.brandName || '?').charAt(0);

    // Compact text
    document.getElementById('cardBrandName').textContent = machine.brandName || 'Unknown Brand';
    document.getElementById('cardMachineId').textContent = machine.machineId || '-';

    // TAG NUMBER - with fallback and debugging
    const tagNoValue = machine.machineTagno || machine.machineId || 'N/A';
    console.log('Tag No to display:', tagNoValue);

    const tagNoElement = document.getElementById('cardTagNo');
    if (tagNoElement) {
        tagNoElement.textContent = tagNoValue;
    }

    document.getElementById('cardType').textContent = machine.typeName || '-';
    document.getElementById('cardBrand').textContent = machine.brandName || '-';
    document.getElementById('cardModel').textContent = machine.machineModel || '-';

    // Category badge - compact
    const categoryBadge = document.getElementById('cardCategory');
    const category = machine.machineCategory || 'MANUAL';
    categoryBadge.textContent = category;
    if (category === 'AUTO') {
        categoryBadge.className = 'px-1.5 py-0.5 rounded text-[8px] font-bold bg-emerald-600 text-white';
    } else {
        categoryBadge.className = 'px-1.5 py-0.5 rounded text-[8px] font-bold bg-sky-600 text-white';
    }

    // Tag number below barcode (duplicate for emphasis)
    const tagNoTextElement = document.getElementById('cardTagNoText');
    if (tagNoTextElement) {
        tagNoTextElement.textContent = tagNoValue;
    }

    // Line information
    const lineRow = document.getElementById('cardLineRow');
    if (lineRow) {
        const lineText = machine.currentLineName || (machine.currentLineId ? 'Line ' + machine.currentLineId : '');
        lineRow.innerHTML = `
            <span class="text-[9px] text-slate-500 font-medium uppercase">Line</span>
            <span class="text-[9px] font-semibold text-slate-800 text-right max-w-[70%]">${lineText}</span>
        `;
    }

    // Reset barcode to loading state
    const barcodeContainer = document.getElementById('cardBarcode');
    if (barcodeContainer) {
        barcodeContainer.innerHTML = '<div class="text-[8px] text-slate-400">Loading barcode...</div>';
    }

    const modal = document.getElementById('cardModal');
    const backdrop = document.getElementById('cardModalBackdrop');
    const content = document.getElementById('cardModalContent');

    modal.classList.remove('hidden');
    void modal.offsetWidth;

    backdrop.classList.remove('opacity-0');
    content.classList.remove('scale-95', 'opacity-0');
    content.classList.add('scale-100', 'opacity-100');

    document.body.style.overflow = 'hidden';

  
    fetch(`/api/machines/${id}/card`)
        .then(response => {
            if (!response.ok) {
                throw new Error("API request failed");
            }
            return response.json();
        })
        .then(data => {
            console.log("Machine card response:", data);

            const barcodeDiv = document.getElementById('cardBarcode');

            if (data && data.barcode) {
                barcodeDiv.innerHTML = `
                <img src="data:image/png;base64,${data.barcode}" 
                     style="width:100%;height:100%;object-fit:contain;max-height:0.9in;" 
                     alt="Barcode">
            `;
            } else {
                barcodeDiv.innerHTML =
                    '<div class="text-[8px] text-slate-400">No barcode</div>';
            }
        })
        .catch(err => {
            console.error("Barcode load error:", err);

            document.getElementById('cardBarcode').innerHTML =
                '<div class="text-[8px] text-slate-400">Error</div>';
        });
}

function closeCardModal() {
    const modal = document.getElementById('cardModal');
    const backdrop = document.getElementById('cardModalBackdrop');
    const content = document.getElementById('cardModalContent');

    backdrop.classList.add('opacity-0');
    content.classList.remove('scale-100', 'opacity-100');
    content.classList.add('scale-95', 'opacity-0');

    setTimeout(() => {
        modal.classList.add('hidden');
        document.body.style.overflow = '';
    }, 300);
}
function printCard() {
    const machine = state.selectedMachine;

    // Get tag number with fallback
    const tagNoValue = machine?.machineTagno || machine?.machineId || 'N/A';

    const printWindow = window.open('', '_blank');
    printWindow.document.write(`
        <!DOCTYPE html>
        <html>
        <head>
            <title>Machine Card - ${tagNoValue}</title>
            <style>
                @page {
                    size: 2.25in 3.25in;
                    margin: 0;
                }
                
                * {
                    margin: 0;
                    padding: 0;
                    box-sizing: border-box;
                }
                
                body {
                    font-family: Arial, sans-serif;
                    background: white;
                    width: 2.25in;
                    height: 3.25in;
                    padding: 0.08in;
                }
                
                #printCard {
                    width: 1.9in;
                    height: 2.9in;
                    background: white;
                    border: 2px solid #1e293b;
                    border-radius: 4px;
                    padding: 0.08in;
                    display: flex;
                    flex-direction: column;
                }
                
                .header {
                    text-align: center;
                    border-bottom: 2px solid #1e293b;
                    padding-bottom: 0.06in;
                    margin-bottom: 0.04in;
                }
                
                .header-row {
                    display: flex;
                    align-items: center;
                    justify-content: center;
                    gap: 4px;
                }
                
                .avatar {
                    width: 0.35in;
                    height: 0.35in;
                    border-radius: 3px;
                    display: flex;
                    align-items: center;
                    justify-content: center;
                    color: white;
                    font-size: 14px;
                    font-weight: bold;
                    flex-shrink: 0;
                }
                
                .header-text {
                    text-align: left;
                }
                
                .brand-name {
                    font-size: 10px;
                    font-weight: bold;
                    color: #0f172a;
                    line-height: 1.1;
                    margin-bottom: 1px;
                }
                
                .unit-name {
                    font-size: 8px;
                    color: #64748b;
                    line-height: 1;
                }
                
                .details {
                    flex: 1;
                    display: flex;
                    flex-direction: column;
                    gap: 2px;
                    margin-bottom: 0.04in;
                }
                
                .detail-row {
                    display: flex;
                    justify-content: space-between;
                    align-items: center;
                    line-height: 1.1;
                }
                
                .detail-label {
                    color: #64748b;
                    font-size: 9px;
                    font-weight: 600;
                    text-transform: uppercase;
                    flex-shrink: 0;
                }
                
                .detail-value {
                    color: #0f172a;
                    font-size: 9px;
                    font-weight: 600;
                    text-align: right;
                    max-width: 65%;
                    overflow: hidden;
                    text-overflow: ellipsis;
                    white-space: nowrap;
                }
                
                .detail-value.mono {
                    font-family: monospace;
                    font-weight: bold;
                }
                
                .detail-value.tag-highlight {
                    font-family: monospace;
                    font-weight: bold;
                    color: #0369a1;
                    background: #f0f9ff;
                    padding: 1px 3px;
                    border-radius: 2px;
                }
                
                .category-badge {
                    padding: 1px 4px;
                    border-radius: 2px;
                    font-size: 8px;
                    font-weight: bold;
                    color: white;
                }
                
                .barcode-section {
                    border-top: 2px solid #1e293b;
                    padding-top: 0.05in;
                    margin-top: auto;
                    text-align: center;
                }
                
                .barcode-container {
                    height: 0.9in;
                    display: flex;
                    align-items: center;
                    justify-content: center;
                    margin-bottom: 0.03in;
                }
                
                .barcode-img {
                    max-width: 100%;
                    max-height: 100%;
                    object-fit: contain;
                }
                
                .barcode-text {
                    font-family: monospace;
                    font-size: 9px;
                    font-weight: bold;
                    color: #0f172a;
                    letter-spacing: 0.15em;
                }
            </style>
        </head>
        <body>
            <div id="printCard">
                <div class="header">
                    <div class="header-row">
                        <div class="avatar" style="background: linear-gradient(135deg, #0ea5e9, #8b5cf6);">
                            ${(machine?.brandName || '?').charAt(0)}
                        </div>
                        <div class="header-text">
                            <div class="brand-name">${machine?.brandName || 'Unknown'}</div>
                            <div class="unit-name">Virtual Sewing Unit</div>
                        </div>
                    </div>
                </div>
                
                <div class="details">
                    <div class="detail-row">
                        <span class="detail-label">ID</span>
                        <span class="detail-value mono">${machine?.machineId || '-'}</span>
                    </div>
                    <div class="detail-row">
                        <span class="detail-label">Tag No</span>
                        <span class="detail-value tag-highlight">${tagNoValue}</span>
                    </div>
                    <div class="detail-row">
                        <span class="detail-label">Type</span>
                        <span class="detail-value">${machine?.typeName || '-'}</span>
                    </div>
                    <div class="detail-row">
                        <span class="detail-label">Brand</span>
                        <span class="detail-value">${machine?.brandName || '-'}</span>
                    </div>
                    <div class="detail-row">
                        <span class="detail-label">Model</span>
                        <span class="detail-value">${machine?.machineModel || '-'}</span>
                    </div>
                    <div class="detail-row">
                        <span class="detail-label">Category</span>
                        <span class="category-badge" style="background: ${machine?.machineCategory === 'AUTO' ? '#059669' : '#0284c7'};">
                            ${machine?.machineCategory || 'MANUAL'}
                        </span>
                    </div>
                    <div class="detail-row">
                        <span class="detail-label">Line</span>
                        <span class="detail-value">${machine?.currentLineName || (machine?.currentLineId ? 'Line ' + machine.currentLineId : '')}</span>
                    </div>
                </div>
                
                <div class="barcode-section">
                    <div class="barcode-container" id="printBarcode">
                        <!-- Barcode will be inserted here -->
                    </div>
                    <div class="barcode-text">${tagNoValue}</div>
                </div>
            </div>
            
            <script>
                // Copy barcode from original card
                const originalBarcode = window.opener.document.getElementById('cardBarcode').innerHTML;
                document.getElementById('printBarcode').innerHTML = originalBarcode;
                
                window.onload = function() {
                    setTimeout(function() {
                        window.print();
                        window.close();
                    }, 300);
                };
            <\/script>
        </body>
        </html>
    `);

    printWindow.document.close();
}

async function downloadCard() {
    const machine = state.selectedMachine;
    if (!machine) return;

    const tagNoValue = machine?.machineTagno || machine?.machineId || 'N/A';

    // Reuse the barcode image already loaded in the visible card modal.
    const barcodeSourceEl = document.getElementById('cardBarcode');
    let barcodeImg = barcodeSourceEl ? barcodeSourceEl.querySelector('img') : null;

    if (barcodeImg && !barcodeImg.complete) {
        await new Promise(resolve => {
            barcodeImg.addEventListener('load', resolve, { once: true });
            barcodeImg.addEventListener('error', resolve, { once: true });
            setTimeout(resolve, 2000);
        });
    }

    // ---- Target physical size (change these two lines to resize) ----
    const WIDTH_IN = 1.9;
    const HEIGHT_IN = 3.0;
    const PX_PER_IN = 96;
    const widthPx = Math.round(WIDTH_IN * PX_PER_IN);
    const heightPx = Math.round(HEIGHT_IN * PX_PER_IN);

    const lineText = machine?.currentLineName || (machine?.currentLineId ? 'Line ' + machine.currentLineId : '');
    const categoryColor = machine?.machineCategory === 'AUTO' ? '#059669' : '#0284c7';
    const barcodeHtml = barcodeImg
        ? `<img src="${barcodeImg.src}" style="max-width:100%;max-height:100%;object-fit:contain;">`
        : '<div style="font-size:8px;color:#94a3b8;">No barcode</div>';

    // IMPORTANT: everything below uses <table> instead of flexbox.
    // html2canvas's flex support is incomplete — it mishandles `gap`,
    // flex-shrink/min-width:0, and align-items:center vertical centering.
    // That's what caused the earlier overlap ("data not visible") and the
    // crooked header. Tables with table-layout:fixed give every cell a
    // deterministic width/vertical-align that html2canvas has always
    // rendered correctly, so we use them for the parts that get rasterized.
    const detailRow = (label, valueHtml) => `
        <tr>
            <td style="width:32%;padding:3px 0;color:#64748b;font-size:8px;font-weight:600;text-transform:uppercase;letter-spacing:0.02em;vertical-align:middle;">${label}</td>
            <td style="width:68%;padding:3px 0;text-align:right;font-size:9px;font-weight:700;color:#000000;vertical-align:middle;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;">${valueHtml}</td>
        </tr>
    `;

    // Build a dedicated, fixed-size card — independent of the modal's
    // responsive Tailwind layout, so it always fits the target box exactly.
    const wrapper = document.createElement('div');
    wrapper.style.position = 'fixed';
    wrapper.style.left = '-9999px';
    wrapper.style.top = '0';
    wrapper.style.width = widthPx + 'px';
    wrapper.style.height = heightPx + 'px';
    wrapper.style.boxSizing = 'border-box';
    wrapper.style.background = '#ffffff';
    wrapper.style.border = '2px solid #1e293b';
    wrapper.style.borderRadius = '4px';
    wrapper.style.padding = '6px';
    wrapper.style.fontFamily = 'Arial, sans-serif';
    wrapper.style.overflow = 'hidden'; // clip, don't let content escape the physical card bounds

    wrapper.innerHTML = `
        <!-- HEADER: a content-sized (not full-width) table, centered via
             text-align on its wrapper. Using width:100% here was the cause
             of the "crooked" look — it pinned the avatar to the left edge
             instead of centering the avatar+text as one unit. table-layout
             stays off table.js's flex path entirely, so vertical-align:
             middle still lines the avatar and text up straight. -->
        <div style="text-align:center;border-bottom:2px solid #1e293b;padding-bottom:4px;">
            <table style="display:inline-table;border-collapse:collapse;">
                <tr>
                    <td style="vertical-align:middle;padding-right:4px;">
                        <div style="width:22px;height:22px;border-radius:3px;text-align:center;line-height:22px;color:white;font-size:11px;font-weight:bold;background:linear-gradient(135deg,#0ea5e9,#8b5cf6);">
                            ${(machine?.brandName || '?').charAt(0)}
                        </div>
                    </td>
                    <td style="vertical-align:middle;text-align:left;white-space:nowrap;">
                        <div style="font-size:9px;font-weight:bold;color:#0f172a;line-height:1.3;">${escapeHtml(machine?.brandName || 'Unknown')}</div>
                        <div style="font-size:7px;color:#64748b;line-height:1.3;">Virtual Sewing Unit</div>
                    </td>
                </tr>
            </table>
        </div>

        <!-- DETAILS: table instead of flex rows, so the value column
             always keeps its own 66% width and ellipses instead of
             overlapping the label column. -->
        <table style="width:100%;border-collapse:collapse;table-layout:fixed;margin-top:4px;">
            ${detailRow('ID', `<span style="font-family:monospace;">${machine?.machineId ?? '-'}</span>`)}
            ${detailRow('Tag No', `<span style="font-family:monospace;color:#0369a1;background:#f0f9ff;padding:0 3px;border-radius:2px;">${escapeHtml(String(tagNoValue))}</span>`)}
            ${detailRow('Type', escapeHtml(machine?.typeName || '-'))}
            ${detailRow('Brand', escapeHtml(machine?.brandName || '-'))}
            ${detailRow('Model', escapeHtml(machine?.machineModel || '-'))}
            ${detailRow('Category', `<span style="padding:1px 4px;border-radius:2px;font-size:7px;font-weight:bold;color:white;background:${categoryColor};">${machine?.machineCategory || 'MANUAL'}</span>`)}
            ${detailRow('Line', escapeHtml(lineText || '-'))}
        </table>

        <!-- Absorbs leftover vertical space, capped so the barcode never
             drifts far from the details block on shorter content. -->
        <div style="height:16px;max-height:24px;"></div>

        <div style="border-top:2px solid #1e293b;padding-top:4px;text-align:center;">
            <div style="height:64px;display:flex;align-items:center;justify-content:center;margin-bottom:2px;">${barcodeHtml}</div>
            <div style="font-family:monospace;font-size:8px;font-weight:bold;color:#0f172a;letter-spacing:0.15em;line-height:1.3;">${escapeHtml(String(tagNoValue))}</div>
        </div>
    `;

    document.body.appendChild(wrapper);

    try {
        const canvas = await html2canvas(wrapper, {
            scale: 4,
            backgroundColor: '#ffffff',
            useCORS: true,
            logging: false,
            width: widthPx,
            height: heightPx
        });

        const link = document.createElement('a');
        const fileNameTag = (machine?.machineTagno || machine?.machineId || 'machine')
            .toString().replace(/\s+/g, '-').toLowerCase();
        link.download = `machine-card-${fileNameTag}.png`;
        link.href = canvas.toDataURL('image/png');
        link.click();

        showToast(`Card downloaded (${WIDTH_IN}" × ${HEIGHT_IN}")`, 'success');
    } catch (err) {
        console.error('Download error:', err);
        showToast(`Failed to download card: ${err.message}`, 'error');
    } finally {
        document.body.removeChild(wrapper);
    }
}




// async function downloadCard() {
//     const original = document.getElementById("cardContent");
//     const originalBarcodeImg = original.querySelector('#cardBarcode img');

//     if (originalBarcodeImg && !originalBarcodeImg.complete) {
//         await new Promise(resolve => {
//             originalBarcodeImg.addEventListener('load', resolve, { once: true });
//             originalBarcodeImg.addEventListener('error', resolve, { once: true });
//             setTimeout(resolve, 2000);
//         });
//     }

//     const clone = original.cloneNode(true);

//     clone.style.width = "1.9in";
//     clone.style.height = "3.1in";
//     clone.style.background = "#ffffff";
//     clone.style.padding = "0.08in";
//     clone.style.border = "2px solid #1e293b";
//     clone.style.borderRadius = "4px";
//     clone.style.position = "fixed";
//     clone.style.left = "-9999px";
//     clone.style.top = "0";
//     clone.style.boxShadow = "none";
//     clone.style.display = "flex";
//     clone.style.flexDirection = "column";

//     const cloneBarcodeImg = clone.querySelector('#cardBarcode img');
//     if (cloneBarcodeImg) {
//         cloneBarcodeImg.style.width = "100%";
//         cloneBarcodeImg.style.height = "100%";
//         cloneBarcodeImg.style.objectFit = "contain";
//     }

//     const machine = state.selectedMachine;
//     const tagNoValue = machine?.machineTagno || machine?.machineId || 'N/A';

//     const tagNoEl = clone.querySelector('#cardTagNo');
//     if (tagNoEl) tagNoEl.textContent = tagNoValue;

//     const tagNoTextEl = clone.querySelector('#cardTagNoText');
//     if (tagNoTextEl) tagNoTextEl.textContent = tagNoValue;

//     document.body.appendChild(clone);

//     try {
//         const widthPx = Math.round(2.25 * 96);
//         const heightPx = Math.round(3.25 * 96);

//         const canvas = await html2canvas(clone, {
//             scale: 4,
//             backgroundColor: "#ffffff",
//             useCORS: true,
//             logging: false,
//             width: widthPx,
//             height: heightPx
//         });

//         const link = document.createElement("a");
//         const fileNameTag = (machine?.machineTagno || machine?.machineId || 'machine').replace(/\s+/g, '-').toLowerCase();
//         link.download = `machine-card-${fileNameTag}.png`;
//         link.href = canvas.toDataURL("image/png");
//         link.click();

//         showToast('Card downloaded (2.25" × 3.25")', 'success');
//     } catch (err) {
//         console.error('Download error:', err);
//         showToast(`Failed to download card: ${err.message}`, 'error');
//     } finally {
//         document.body.removeChild(clone);
//     }
// }
function showLoading(show) {
    document.getElementById('loadingState').classList.toggle('hidden', !show);
}

function showError(message) {
    document.getElementById('errorState').classList.remove('hidden');
    document.getElementById('errorMessage').textContent = message;
}

function hideError() {
    document.getElementById('errorState').classList.add('hidden');
}

function escapeString(str) {
    return (str || '').replace(/'/g, "\\'").replace(/"/g, '&quot;');
}

function showToast(message, type = 'info') {
    const container = document.getElementById('toastContainer');

    const toast = document.createElement('div');
    toast.className = `pointer-events-auto flex items-center gap-3 px-4 py-3 rounded-xl shadow-lg transform transition-all duration-300 translate-y-10 opacity-0 ${type === 'error' ? 'bg-rose-500/90 text-white' :
            type === 'success' ? 'bg-emerald-500/90 text-white' :
                'bg-sky-500/90 text-white'
        }`;

    const icon = type === 'error' ? 'alert-circle' :
        type === 'success' ? 'check-circle' :
            'info';

    toast.innerHTML = `
        <i data-lucide="${icon}" class="w-5 h-5"></i>
        <span class="font-medium text-sm">${message}</span>
    `;

    container.appendChild(toast);

    if (typeof lucide !== 'undefined') {
        lucide.createIcons();
    }

    requestAnimationFrame(() => {
        toast.classList.remove('translate-y-10', 'opacity-0');
    });

    setTimeout(() => {
        toast.classList.add('translate-y-10', 'opacity-0');
        setTimeout(() => toast.remove(), 300);
    }, 3000);}