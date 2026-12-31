// ===================== STATE =====================
const PAGE_SIZE = 24;
const CARD_WIDTH_IN = 1.9;
const CARD_HEIGHT_IN = 3.0;

const state = {
    view: 'grid',
    machines: [],
    filters: { search: '', typeId: '', brandId: '' },
    pagination: { page: 1, pageSize: PAGE_SIZE, totalCount: 0, totalPages: 0 },
    deletingId: null,
    selectedMachine: null,
    barcodeSrc: null,
    saving: false
};

const brandColors = [
    'from-sky-500 to-cyan-500',
    'from-violet-500 to-purple-600',
    'from-emerald-500 to-teal-600',
    'from-amber-500 to-orange-600',
    'from-rose-500 to-pink-600',
    'from-blue-500 to-indigo-600',
    'from-slate-500 to-slate-600'
];

let loadSequence = 0;
let tagSequence = 0;

// ===================== HELPERS =====================
const byId = id => document.getElementById(id);

const escapeHtml = value => String(value ?? '').replace(/[&<>"']/g,
    c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

const findMachine = id => state.machines.find(m => m.machineId === id);
const brandColor = m => brandColors[(m.brandId || 0) % brandColors.length];
const initialOf = m => escapeHtml((m.brandName || '?').charAt(0).toUpperCase());
const titleOf = m => m.machineName || m.machineTagno || '-';

function refreshIcons() {
    if (typeof lucide !== 'undefined') lucide.createIcons();
}

function debounce(fn, wait) {
    let timer;
    const debounced = (...args) => {
        clearTimeout(timer);
        timer = setTimeout(() => fn(...args), wait);
    };
    debounced.cancel = () => clearTimeout(timer);
    return debounced;
}

async function request(url, options) {
    const response = await fetch(url, options);
    if (response.redirected) throw new Error('Your session has expired. Please sign in again.');
    if (response.status === 204) return null;

    const data = await response.json().catch(() => null);

    if (!response.ok) {
        const validation = data?.errors ? Object.values(data.errors).flat().join(' ') : null;
        const fallback = response.status === 403 ? 'You do not have permission for this action.' : `HTTP ${response.status}`;
        throw new Error(data?.message || data?.error || validation || data?.title || fallback);
    }
    if (data === null) throw new Error('Unexpected response from server.');
    return data;
}

// ===================== INIT =====================
const searchLater = debounce(() => {
    state.filters.search = byId('searchInput').value.trim();
    state.pagination.page = 1;
    loadMachines();
}, 300);

const validateTagLater = debounce(validateTag, 500);

document.addEventListener('DOMContentLoaded', () => {
    setupEventListeners();
    refreshIcons();
    loadLookups();
    loadMachines();
});

function setupEventListeners() {
    byId('searchInput').addEventListener('input', searchLater);

    ['typeId', 'brandId'].forEach(key => {
        const select = byId(key === 'typeId' ? 'typeFilter' : 'brandFilter');
        select.addEventListener('change', () => {
            state.filters[key] = select.value;
            state.pagination.page = 1;
            loadMachines();
        });
    });

    byId('machineTagno').addEventListener('input', () => {
        resetTagValidation();
        validateTagLater();
    });

    document.addEventListener('keydown', e => {
        if (e.key !== 'Escape') return;
        if (!byId('machineModal').classList.contains('hidden')) closeModal();
        if (!byId('deleteModal').classList.contains('hidden')) closeDeleteModal();
        if (!byId('cardModal').classList.contains('hidden')) closeCardModal();
    });
}

// ===================== DATA =====================
async function loadLookups() {
    try {
        const [types, brands] = await Promise.all([
            request('/api/machine-types/lookup'),
            request('/api/machine-brands/lookup')
        ]);

        fillSelect('typeFilter', types, 'typeId', 'typeName', 'All Types');
        fillSelect('typeId', types, 'typeId', 'typeName', 'Select');
        fillSelect('brandFilter', brands, 'brandId', 'brandName', 'All Brands');
        fillSelect('brandId', brands, 'brandId', 'brandName', 'Select');

        byId('typesCount').textContent = types.length;
        byId('brandsCount').textContent = brands.length;
    } catch (error) {
        showToast(`Could not load types and brands. ${error.message}`, 'error');
    }
}

function fillSelect(id, items, valueKey, textKey, placeholder) {
    const select = byId(id);
    select.replaceChildren(new Option(placeholder, ''), ...items.map(i => new Option(i[textKey], i[valueKey])));
}

async function loadMachines() {
    const sequence = ++loadSequence;
    const { search, typeId, brandId } = state.filters;
    showLoading();

    try {
        const params = new URLSearchParams();
        if (typeId) params.set('typeId', typeId);
        if (brandId) params.set('brandId', brandId);

        if (search) {
            params.set('term', search);
        } else {
            params.set('page', state.pagination.page);
            params.set('pageSize', PAGE_SIZE);
        }

        const data = await request(`/api/machines${search ? '/search' : ''}?${params}`);
        if (sequence !== loadSequence) return; // a newer request is running

        state.machines = (data.items ?? []).map(m => ({ ...m, machineCategory: m.machineCategory || 'MANUAL' }));
        state.pagination = search
            ? { page: 1, pageSize: state.machines.length, totalCount: data.totalCount, totalPages: 1 }
            : { page: data.page, pageSize: data.pageSize, totalCount: data.totalCount, totalPages: data.totalPages };

        byId('totalCount').textContent = state.pagination.totalCount;
        byId('pageCount').textContent = state.machines.length;
        byId('loadingState').classList.add('hidden');
        render();
    } catch (error) {
        if (sequence !== loadSequence) return;
        byId('loadingState').classList.add('hidden');
        byId('errorMessage').textContent = error.message;
        byId('errorState').classList.remove('hidden');
    }
}

function showLoading() {
    ['errorState', 'emptyState', 'gridView', 'listView', 'pagination'].forEach(id => byId(id).classList.add('hidden'));
    byId('loadingState').classList.remove('hidden');
}

// ===================== RENDER =====================
function render() {
    const empty = state.machines.length === 0;
    byId('emptyState').classList.toggle('hidden', !empty);
    byId('pagination').classList.toggle('hidden', empty);
    byId('gridView').classList.toggle('hidden', empty || state.view !== 'grid');
    byId('listView').classList.toggle('hidden', empty || state.view !== 'list');

    if (!empty) {
        if (state.view === 'grid') renderGrid();
        else renderList();
        renderPagination();
    }

    refreshIcons();
    if (typeof AOS !== 'undefined') AOS.refreshHard();
}

function lineBadge(m) {
    return m.currentLineName?.trim()
        ? `<span class="px-2 py-1 rounded-md bg-violet-500/20 text-violet-400 text-xs font-medium border border-violet-500/30">${escapeHtml(m.currentLineName)}</span>`
        : `<span class="px-2 py-1 rounded-md bg-slate-700/50 text-slate-400 text-xs font-medium border border-slate-600">Unassigned</span>`;
}

function renderGrid() {
    byId('gridView').innerHTML = state.machines.map((m, i) => `
        <div class="glass-card rounded-2xl overflow-hidden card-hover" data-aos="fade-up" data-aos-delay="${(i % 4) * 100}">
            <div class="h-36 bg-gradient-to-br from-slate-800 to-slate-900 relative overflow-hidden">
                <span class="absolute top-3 right-3 px-2 py-1 rounded-full text-xs font-bold border border-current ${m.machineCategory === 'AUTO' ? 'bg-emerald-500/20 text-emerald-400' : 'bg-sky-500/20 text-sky-400'}">${escapeHtml(m.machineCategory)}</span>
                <div class="absolute inset-0 flex items-center justify-center">
                    <div class="w-16 h-16 rounded-2xl bg-gradient-to-br ${brandColor(m)} flex items-center justify-center text-white text-2xl font-bold shadow-lg">${initialOf(m)}</div>
                </div>
                <div class="absolute bottom-3 left-3 right-3 flex justify-between text-xs">
                    <span class="px-2 py-1 rounded bg-slate-900/80 text-slate-300 border border-slate-700">${escapeHtml(m.brandName || 'Unknown')}</span>
                    <span class="px-2 py-1 rounded bg-sky-500/20 text-sky-400 border border-sky-500/30">${escapeHtml(m.typeName || 'Unknown')}</span>
                </div>
            </div>
            <div class="p-4">
                <h3 class="text-base font-bold text-white mb-1 truncate" title="${escapeHtml(titleOf(m))}">${escapeHtml(titleOf(m))}</h3>
                <p class="text-slate-500 text-xs font-mono mb-3">ID: ${m.machineId}</p>
                <div class="space-y-1 mb-3 text-xs text-slate-400">
                    <div class="flex items-center gap-2"><i data-lucide="hash" class="w-4 h-4 text-slate-600"></i><span class="truncate">${escapeHtml(m.machineModel || '-')}</span></div>
                    <div class="flex items-center gap-2"><i data-lucide="tag" class="w-4 h-4 text-slate-600"></i><span class="truncate">${escapeHtml(m.machineTagno || '-')}</span></div>
                    <div class="flex items-center gap-2 pt-1 border-t border-slate-700/50"><i data-lucide="factory" class="w-4 h-4 text-violet-400"></i>${lineBadge(m)}</div>
                </div>
                <div class="flex gap-2">
                    <button type="button" onclick="editMachine(${m.machineId})" class="flex-1 py-2 bg-slate-800 hover:bg-sky-600 border border-slate-700 rounded-lg text-slate-300 hover:text-white text-xs font-medium flex items-center justify-center gap-1"><i data-lucide="pencil" class="w-3 h-3"></i>Edit</button>
                    <button type="button" onclick="showCard(${m.machineId})" title="View" class="w-8 h-8 bg-slate-800 hover:bg-emerald-600 border border-slate-700 rounded-lg text-slate-400 hover:text-white flex items-center justify-center"><i data-lucide="credit-card" class="w-4 h-4"></i></button>
                    <button type="button" onclick="confirmDelete(${m.machineId})" title="Delete" class="w-8 h-8 bg-slate-800 hover:bg-rose-600 border border-slate-700 rounded-lg text-slate-400 hover:text-white flex items-center justify-center"><i data-lucide="trash-2" class="w-4 h-4"></i></button>
                </div>
            </div>
        </div>`).join('');
}

function renderList() {
    byId('listTableBody').innerHTML = state.machines.map(m => `
        <tr class="hover:bg-slate-800/30 transition-colors group">
            <td class="py-3 px-6">
                <div class="flex items-center gap-3">
                    <div class="w-10 h-10 rounded-lg bg-gradient-to-br ${brandColor(m)} flex items-center justify-center text-white font-bold text-sm">${initialOf(m)}</div>
                    <div>
                        <div class="font-bold text-white text-sm">${escapeHtml(titleOf(m))}</div>
                        <div class="text-xs text-slate-500 font-mono">ID: ${m.machineId}</div>
                    </div>
                </div>
            </td>
            <td class="py-3 px-6 text-xs text-slate-400">
                <div>Model: ${escapeHtml(m.machineModel || '-')}</div>
                <div>Tag: ${escapeHtml(m.machineTagno || '-')}</div>
            </td>
            <td class="py-3 px-6"><span class="px-2 py-1 rounded-full text-xs font-medium bg-sky-500/10 text-sky-400 border border-sky-500/20">${escapeHtml(m.typeName || 'Unknown')}</span></td>
            <td class="py-3 px-6"><span class="px-2 py-1 rounded-full text-xs font-medium bg-violet-500/10 text-violet-400 border border-violet-500/20">${escapeHtml(m.brandName || 'Unknown')}</span></td>
            <td class="py-3 px-6"><span class="px-2 py-1 rounded-full text-xs font-medium border border-current ${m.machineCategory === 'AUTO' ? 'bg-emerald-500/10 text-emerald-400' : 'bg-amber-500/10 text-amber-400'}">${escapeHtml(m.machineCategory)}</span></td>
            <td class="py-3 px-6">${lineBadge(m)}</td>
            <td class="py-3 px-6">
                <div class="flex justify-end gap-1 opacity-0 group-hover:opacity-100 transition-opacity">
                    <button type="button" onclick="editMachine(${m.machineId})" title="Edit" class="w-8 h-8 rounded bg-slate-800 hover:bg-sky-600 text-slate-400 hover:text-white flex items-center justify-center"><i data-lucide="pencil" class="w-4 h-4"></i></button>
                    <button type="button" onclick="showCard(${m.machineId})" title="View" class="w-8 h-8 rounded bg-slate-800 hover:bg-emerald-600 text-slate-400 hover:text-white flex items-center justify-center"><i data-lucide="credit-card" class="w-4 h-4"></i></button>
                    <button type="button" onclick="confirmDelete(${m.machineId})" title="Delete" class="w-8 h-8 rounded bg-slate-800 hover:bg-rose-600 text-slate-400 hover:text-white flex items-center justify-center"><i data-lucide="trash-2" class="w-4 h-4"></i></button>
                </div>
            </td>
        </tr>`).join('');
}

function renderPagination() {
    const { page, pageSize, totalCount, totalPages } = state.pagination;

    byId('paginationStart').textContent = (page - 1) * pageSize + 1;
    byId('paginationEnd').textContent = Math.min(page * pageSize, totalCount);
    byId('paginationTotal').textContent = totalCount;

    const first = Math.max(1, Math.min(page - 2, totalPages - 4));
    const last = Math.min(totalPages, first + 4);

    const button = (target, label, disabled, active) => `
        <button type="button" onclick="goToPage(${target})" ${disabled ? 'disabled' : ''}
                class="w-9 h-9 rounded-lg font-medium text-sm flex items-center justify-center disabled:opacity-40 disabled:cursor-not-allowed ${active ? 'bg-gradient-to-r from-sky-600 to-sky-500 text-white shadow-lg' : 'bg-slate-800 hover:bg-slate-700 text-slate-300'}">${label}</button>`;

    let html = button(page - 1, '<i data-lucide="chevron-left" class="w-4 h-4"></i>', page <= 1);
    for (let p = first; p <= last; p++) html += button(p, p, false, p === page);
    html += button(page + 1, '<i data-lucide="chevron-right" class="w-4 h-4"></i>', page >= totalPages);

    byId('paginationControls').innerHTML = html;
}

function toggleView() {
    state.view = state.view === 'grid' ? 'list' : 'grid';
    const isGrid = state.view === 'grid';

    byId('viewToggleBtn').innerHTML =
        `<i data-lucide="${isGrid ? 'layout-grid' : 'list'}" class="w-4 h-4 text-sky-400"></i><span class="text-dark-muted">${isGrid ? 'Grid' : 'List'}</span>`;

    // Don't redraw over a loading or error screen
    const busy = ['loadingState', 'errorState'].some(id => !byId(id).classList.contains('hidden'));
    if (busy) refreshIcons();
    else render();
}

function goToPage(page) {
    if (page < 1 || page > state.pagination.totalPages) return;
    state.pagination.page = page;
    loadMachines();
    window.scrollTo({ top: 0, behavior: 'smooth' });
}

function resetFilters() {
    searchLater.cancel();
    state.filters = { search: '', typeId: '', brandId: '' };
    state.pagination.page = 1;
    ['searchInput', 'typeFilter', 'brandFilter'].forEach(id => byId(id).value = '');
    loadMachines();
}

// ===================== MODALS =====================
function openDialog(id) {
    const modal = byId(id);
    modal.classList.remove('hidden');
    void modal.offsetWidth; // force reflow for the transition
    byId(`${id}Backdrop`).classList.remove('opacity-0');
    byId(`${id}Content`).classList.remove('scale-95', 'opacity-0');
    document.body.style.overflow = 'hidden';
}

function closeDialog(id) {
    byId(`${id}Backdrop`).classList.add('opacity-0');
    byId(`${id}Content`).classList.add('scale-95', 'opacity-0');
    setTimeout(() => {
        byId(id).classList.add('hidden');
        document.body.style.overflow = '';
    }, 300);
}

const closeModal = () => closeDialog('machineModal');
const closeDeleteModal = () => closeDialog('deleteModal');
const closeCardModal = () => closeDialog('cardModal');

function openAddModal() {
    openMachineForm(null);
}

function editMachine(id) {
    const machine = findMachine(id);
    if (machine) openMachineForm(machine);
}

function openMachineForm(m) {
    byId('machineForm').reset();
    resetTagValidation();

    byId('machineId').value = m?.machineId ?? '';
    byId('machineName').value = m?.machineName ?? '';
    byId('machineModel').value = m?.machineModel ?? '';
    byId('machineTagno').value = m?.machineTagno ?? '';
    byId('typeId').value = m?.typeId ?? '';
    byId('brandId').value = m?.brandId ?? '';

    const category = m?.machineCategory === 'AUTO' ? 'AUTO' : 'MANUAL';
    document.querySelector(`input[name="machineCategory"][value="${category}"]`).checked = true;

    byId('modalTitle').textContent = m ? 'Edit Machine' : 'Add Machine';
    byId('saveBtnText').textContent = m ? 'Update' : 'Save';
    openDialog('machineModal');
}

// ===================== TAG VALIDATION =====================
function checkTag(tagNo) {
    const params = new URLSearchParams({ tagNo });
    const id = byId('machineId').value;
    if (id) params.set('excludeId', id);
    return request(`/api/machines/validate-tag?${params}`);
}

function setTagFeedback(valid, message) {
    byId('machineTagno').style.borderColor = valid ? '#10b981' : '#f43f5e';
    const feedback = byId('tagFeedback');
    feedback.textContent = message;
    feedback.className = `mt-1 text-sm ${valid ? 'text-emerald-400' : 'text-rose-400'}`;
}

function resetTagValidation() {
    tagSequence++;
    validateTagLater.cancel();
    byId('machineTagno').style.borderColor = '';
    byId('tagFeedback').className = 'hidden mt-1 text-sm';
}

async function validateTag() {
    const tag = byId('machineTagno').value.trim();
    if (tag.length < 2) return;
    const sequence = ++tagSequence;

    try {
        const result = await checkTag(tag);
        if (sequence !== tagSequence) return;
        setTagFeedback(result.valid, result.valid ? 'Tag number is available' : result.message);
    } catch (error) {
        console.error('Tag validation failed:', error);
    }
}

// ===================== SAVE / DELETE =====================
function setBusy(prefix, busy, label) {
    byId(`${prefix}Btn`).disabled = busy;
    byId(`${prefix}Spinner`).classList.toggle('hidden', !busy);
    byId(`${prefix}BtnText`).textContent = label;
}

async function saveMachine() {
    if (state.saving) return;

    const id = Number(byId('machineId').value) || 0;
    const data = {
        machineName: byId('machineName').value.trim(),
        machineTagno: byId('machineTagno').value.trim(),
        machineModel: byId('machineModel').value.trim(),
        machineCategory: document.querySelector('input[name="machineCategory"]:checked')?.value || 'MANUAL',
        typeId: Number(byId('typeId').value),
        brandId: Number(byId('brandId').value),
        ...(id && { machineId: id })
    };

    if (!data.machineName || !data.machineTagno || !data.typeId || !data.brandId) {
        showToast('Please fill in all required fields', 'error');
        return;
    }

    state.saving = true;
    resetTagValidation();
    setBusy('save', true, 'Saving...');

    try {
        const check = await checkTag(data.machineTagno);
        if (!check.valid) {
            setTagFeedback(false, check.message);
            byId('machineTagno').focus();
            return;
        }

        await request(id ? `/api/machines/${id}` : '/api/machines', {
            method: id ? 'PUT' : 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(data)
        });

        closeModal();
        showToast(id ? 'Machine updated successfully' : 'Machine created successfully', 'success');
        loadMachines();
    } catch (error) {
        showToast(error.message, 'error');
    } finally {
        state.saving = false;
        setBusy('save', false, id ? 'Update' : 'Save');
    }
}

function confirmDelete(id) {
    const machine = findMachine(id);
    if (!machine) return;

    state.deletingId = id;
    byId('deleteMachineName').textContent = titleOf(machine);
    openDialog('deleteModal');
}

async function deleteMachine() {
    const id = state.deletingId;
    if (!id) return;

    setBusy('delete', true, 'Deleting...');
    try {
        await request(`/api/machines/${id}`, { method: 'DELETE' });
        state.deletingId = null;
        closeDeleteModal();
        showToast('Deleted successfully', 'success');
        loadMachines();
    } catch (error) {
        showToast(error.message, 'error');
    } finally {
        setBusy('delete', false, 'Delete');
    }
}

// ===================== MACHINE CARD =====================
// Tables, not flexbox, for rows: html2canvas renders them reliably
function buildCardHtml(m, barcodeSrc, placeholder = 'Loading barcode...') {
    const tag = escapeHtml(m.machineTagno || m.machineId);
    const line = escapeHtml(m.currentLineName || (m.currentLineId ? `Line ${m.currentLineId}` : '-'));
    const categoryColor = m.machineCategory === 'AUTO' ? '#059669' : '#0284c7';

    const row = (label, value) => `
        <tr>
            <td style="width:32%;padding:3px 0;color:#64748b;font-size:8px;font-weight:600;text-transform:uppercase;vertical-align:middle;">${label}</td>
            <td style="width:68%;padding:3px 0;color:#000;font-size:9px;font-weight:700;text-align:right;vertical-align:middle;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;">${value}</td>
        </tr>`;

    const barcode = barcodeSrc
        ? `<img src="${barcodeSrc}" alt="Barcode" style="display:inline-block;max-width:100%;max-height:64px;">`
        : `<span style="font-size:8px;color:#94a3b8;">${placeholder}</span>`;

    return `
    <div style="width:${CARD_WIDTH_IN}in;height:${CARD_HEIGHT_IN}in;box-sizing:border-box;background:#fff;border:2px solid #1e293b;border-radius:4px;padding:6px;overflow:hidden;font-family:Arial,sans-serif;display:flex;flex-direction:column;">
        <div style="text-align:center;border-bottom:2px solid #1e293b;padding-bottom:4px;">
            <table style="display:inline-table;border-collapse:collapse;">
                <tr>
                    <td style="vertical-align:middle;padding-right:4px;">
                        <div style="width:22px;height:22px;line-height:22px;border-radius:3px;text-align:center;color:#fff;font-size:11px;font-weight:bold;background:#0ea5e9;">${initialOf(m)}</div>
                    </td>
                    <td style="vertical-align:middle;text-align:left;">
                        <div style="font-size:9px;font-weight:bold;color:#0f172a;line-height:1.3;">${escapeHtml(m.brandName || 'Unknown')}</div>
                        <div style="font-size:7px;color:#64748b;line-height:1.3;">Virtual Sewing Unit</div>
                    </td>
                </tr>
            </table>
        </div>
        <table style="width:100%;border-collapse:collapse;table-layout:fixed;margin-top:4px;">
            ${row('ID', m.machineId)}
            ${row('Tag No', `<span style="font-family:monospace;color:#0369a1;">${tag}</span>`)}
            ${row('Type', escapeHtml(m.typeName || '-'))}
            ${row('Brand', escapeHtml(m.brandName || '-'))}
            ${row('Model', escapeHtml(m.machineModel || '-'))}
            ${row('Category', `<span style="color:${categoryColor};">${escapeHtml(m.machineCategory)}</span>`)}
            ${row('Line', line)}
        </table>
        <div style="margin-top:auto;border-top:2px solid #1e293b;padding-top:4px;text-align:center;">
            <div style="height:64px;line-height:64px;">${barcode}</div>
            <div style="font-family:monospace;font-size:8px;font-weight:bold;color:#0f172a;letter-spacing:0.15em;">${tag}</div>
        </div>
    </div>`;
}

function setCardActions(enabled) {
    document.querySelectorAll('.card-action').forEach(b => b.disabled = !enabled);
}

async function showCard(id) {
    const machine = findMachine(id);
    if (!machine) return;

    state.selectedMachine = machine;
    state.barcodeSrc = null;
    setCardActions(false);
    byId('cardPreview').innerHTML = buildCardHtml(machine, null);
    openDialog('cardModal');

    try {
        const data = await request(`/api/machines/${id}/card`);
        if (state.selectedMachine !== machine) return; // another card was opened

        state.barcodeSrc = data.barcode ? `data:image/png;base64,${data.barcode}` : null;
        byId('cardPreview').innerHTML = buildCardHtml(machine, state.barcodeSrc, 'No barcode');
        setCardActions(!!state.barcodeSrc);
    } catch (error) {
        if (state.selectedMachine !== machine) return;
        byId('cardPreview').innerHTML = buildCardHtml(machine, null, 'Barcode error');
        showToast(error.message, 'error');
    }
}

async function printCard() {
    const { selectedMachine: machine, barcodeSrc } = state;
    if (!machine || !barcodeSrc) return;

    const win = window.open('', '_blank');
    if (!win) {
        showToast('Allow pop-ups to print the card', 'error');
        return;
    }

    win.document.write(`<!DOCTYPE html>
        <html>
        <head>
            <title>Machine Card - ${escapeHtml(machine.machineTagno || machine.machineId)}</title>
            <style>
                @page { size: 2.25in 3.25in; margin: 0; }
                body { margin: 0; padding: 0.08in; -webkit-print-color-adjust: exact; print-color-adjust: exact; }
            </style>
        </head>
        <body>${buildCardHtml(machine, barcodeSrc)}</body>
        </html>`);
    win.document.close();

    try {
        await win.document.querySelector('img').decode();
        win.focus();
        win.print();
        win.close();
    } catch (error) {
        showToast('Could not print the card', 'error');
    }
}

async function downloadCard() {
    const { selectedMachine: machine, barcodeSrc } = state;
    if (!machine || !barcodeSrc) return;

    const wrapper = document.createElement('div');
    wrapper.style.cssText = 'position:fixed;left:-9999px;top:0;';
    wrapper.innerHTML = buildCardHtml(machine, barcodeSrc);
    document.body.appendChild(wrapper);

    try {
        await wrapper.querySelector('img').decode();
        const canvas = await html2canvas(wrapper.firstElementChild, { scale: 4, backgroundColor: '#ffffff', logging: false });

        const link = document.createElement('a');
        link.download = `machine-card-${String(machine.machineTagno || machine.machineId).replace(/\s+/g, '-').toLowerCase()}.png`;
        link.href = canvas.toDataURL('image/png');
        link.click();
        showToast('Card downloaded', 'success');
    } catch (error) {
        showToast(`Failed to download card: ${error.message}`, 'error');
    } finally {
        wrapper.remove();
    }
}

// ===================== TOAST =====================
function showToast(message, type = 'info') {
    const styles = {
        error: ['bg-rose-500/90', 'alert-circle'],
        success: ['bg-emerald-500/90', 'check-circle'],
        info: ['bg-sky-500/90', 'info']
    };
    const [background, icon] = styles[type] || styles.info;

    const toast = document.createElement('div');
    toast.className = `pointer-events-auto flex items-center gap-3 px-4 py-3 rounded-xl shadow-lg text-white transform transition-all duration-300 translate-y-10 opacity-0 ${background}`;
    toast.innerHTML = `<i data-lucide="${icon}" class="w-5 h-5"></i><span class="font-medium text-sm">${escapeHtml(message)}</span>`;

    byId('toastContainer').appendChild(toast);
    refreshIcons();
    requestAnimationFrame(() => toast.classList.remove('translate-y-10', 'opacity-0'));

    setTimeout(() => {
        toast.classList.add('translate-y-10', 'opacity-0');
        setTimeout(() => toast.remove(), 300);
    }, 3000);
}