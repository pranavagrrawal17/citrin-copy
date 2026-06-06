// State Management
let authToken = localStorage.getItem('token') || '';
let currentUser = JSON.parse(localStorage.getItem('user')) || null;
let employees = [];
let todayCheckins = [];
let pendingLeaves = [];
let calendarLeaves = [];
let leavesToday = [];
let managerTeam = [];
let directoryEmployees = [];
let allLeavesAuditData = [];
let map = null;
let markers = {}; // employeeId -> Leaflet marker
let hubConnection = null;
let workTimerInterval = null;
let autoRefreshInterval = null;

/**
 * Resolves the best profile image URL for an employee.
 * Prefers profilePictureUrl; falls back to profileImagePath which is a
 * Windows server path like 'wwwroot\profileuploads\photo.jpg' and converts
 * it to a browser-accessible URL like '/profileuploads/photo.jpg'.
 */
function getProfileImageUrl(emp) {
    if (emp.profilePictureUrl && emp.profilePictureUrl.trim()) {
        return emp.profilePictureUrl.trim();
    }
    const rawPath = emp.profileImagePath || emp.ProfileImagePath;
    if (rawPath && rawPath.trim()) {
        // Normalize backslashes to forward slashes
        let normalized = rawPath.trim().replace(/\\/g, '/');
        // Strip leading 'wwwroot/' prefix since that is the web root
        normalized = normalized.replace(/^wwwroot\//i, '/');
        // Ensure it starts with /
        if (!normalized.startsWith('/')) normalized = '/' + normalized;
        return normalized;
    }
    return null;
}

function escapeHtml(unsafe) {
    if (!unsafe) return '';
    return unsafe
         .replace(/&/g, "&amp;")
         .replace(/</g, "&lt;")
         .replace(/>/g, "&gt;")
         .replace(/"/g, "&quot;")
         .replace(/'/g, "&#039;");
}

function createMapsLink(address) {
    if (!address) return '';
    try {
        const parts = address.split(', Lon: ');
        if (parts.length === 2 && parts[0].startsWith('Lat: ')) {
            const lat = parts[0].substring(5);
            const lon = parts[1];
            return `<a href="https://maps.google.com/?q=${lat},${lon}" target="_blank" style="color: var(--primary-color); font-size: 0.8rem; text-decoration: none; margin-left: 5px;">📍 Open in Maps</a>`;
        }
    } catch (e) {}
    return `<a href="https://maps.google.com/?q=${encodeURIComponent(address)}" target="_blank" style="color: var(--primary-color); font-size: 0.8rem; text-decoration: none; margin-left: 5px;">📍 Open in Maps</a>`;
}

function resolveImageSrc(urlOrBase64) {
    if (!urlOrBase64) return '';
    if (urlOrBase64.length < 500 && (urlOrBase64.startsWith('/uploads') || urlOrBase64.startsWith('http'))) {
        return urlOrBase64;
    }
    if (urlOrBase64.startsWith('data:image')) {
        return urlOrBase64;
    }
    return `data:image/jpeg;base64,${urlOrBase64}`;
}

function parseUtcDate(dateStr) {
    if (!dateStr) return null;
    if (dateStr.endsWith('Z') || dateStr.includes('+')) {
        return new Date(dateStr);
    }
    // Server returns naive IST timestamps (e.g. 2026-05-23T16:54:39)
    // We must append +05:30 to tell the browser it is IST, not UTC.
    return new Date(dateStr + '+05:30');
}

function calculateDuration(checkInStr, checkOutStr) {
    if (!checkInStr) return '0m';
    const checkIn = parseUtcDate(checkInStr);
    if (!checkIn) return '0m';
    const checkOut = checkOutStr ? parseUtcDate(checkOutStr) : new Date();
    const diffMs = checkOut - checkIn;
    if (diffMs < 0) return '0m';
    
    const diffHrs = Math.floor(diffMs / 3600000);
    const remMins = Math.floor((diffMs % 3600000) / 60000);
    
    if (diffHrs > 0) {
        return `${diffHrs}h ${remMins}m`;
    }
    return `${remMins}m`;
}

async function fetchCurrentMonthApprovedLeaves() {
    try {
        const now = new Date();
        const year = now.getFullYear();
        const month = now.getMonth() + 1;
        const res = await fetchWithAuth(`/api/leave/calendar?year=${year}&month=${month}`);
        calendarLeaves = await res.json();
    } catch (err) {
        console.error("Failed to fetch calendar leaves", err);
    }
}

function isEmployeeOnLeaveToday(employeeId) {
    if (!calendarLeaves || calendarLeaves.length === 0) return false;
    
    const today = new Date();
    today.setHours(0,0,0,0);
    
    return calendarLeaves.some(leave => {
        if (leave.employeeId !== employeeId) return false;
        
        const start = parseUtcDate(leave.startDate);
        const end = parseUtcDate(leave.endDate);
        if (!start || !end) return false;
        
        start.setHours(0,0,0,0);
        end.setHours(23,59,59,999);
        return today >= start && today <= end;
    });
}

function startAutoRefresh(pageId) {
    if (autoRefreshInterval) {
        clearInterval(autoRefreshInterval);
        autoRefreshInterval = null;
    }
    
    if (pageId !== 'admin-grid' && pageId !== 'manager-grid' && pageId !== 'employee-grid') {
        return; // No auto refresh on subpages
    }
    
    const refreshActivePage = async () => {
        try {
            if (pageId === 'admin-grid' && (currentUser?.role === 'Admin' || currentUser?.role === 'HR')) {
                await refreshAdminData();
            } else if (pageId === 'manager-grid' && currentUser?.role === 'Manager') {
                await refreshManagerData();
            } else if (pageId === 'employee-grid') {
                await refreshEmployeeData();
            }
        } catch (e) {
            console.error("Auto refresh failed", e);
        }
    };

    // Auto-refresh every 15 seconds
    autoRefreshInterval = setInterval(refreshActivePage, 15000);
}

// Helpers to explicitly format as IST
function formatTimeIst(date) {
    if (!date) return null;
    return date.toLocaleTimeString('en-IN', { timeZone: 'Asia/Kolkata', hour: '2-digit', minute: '2-digit' });
}

function formatDateIst(date) {
    if (!date) return null;
    return date.toLocaleDateString('en-IN', { timeZone: 'Asia/Kolkata' });
}

// DOM Elements
const authSection = document.getElementById('auth-section');
const dashboardSection = document.getElementById('dashboard-section');
const loginForm = document.getElementById('login-form');
const loginError = document.getElementById('login-error');
const usernameInput = document.getElementById('username');
const passwordInput = document.getElementById('password');
const logoutBtn = document.getElementById('logout-btn');
const profileName = document.getElementById('profile-name');
const profileRole = document.getElementById('profile-role');
const userAvatar = document.getElementById('user-avatar');

// Directory Elements (Removed topbar buttons)
const directoryGrid = document.getElementById('directory-grid');
const directoryCardsContainer = document.getElementById('directory-cards-container');
const directoryLoading = document.getElementById('directory-loading');
const directoryError = document.getElementById('directory-error');

// Admin Stats Elements
const statEmployees = document.getElementById('stat-employees');
const statActive = document.getElementById('stat-active');
const statLeaves = document.getElementById('stat-leaves');

// Add Employee Modal Elements
const addEmployeeModal = document.getElementById('add-employee-modal');
const showAddEmployeeModalBtn = document.getElementById('show-add-employee-modal-btn');
const closeAddEmployeeModalBtn = document.getElementById('close-add-employee-modal-btn');
const addEmployeeForm = document.getElementById('add-employee-form');
const addEmployeeError = document.getElementById('add-employee-error');

// Admin Column Containers
const employeeListContainer = document.getElementById('employee-list-container');
const employeeSearch = document.getElementById('employee-search');
const leavesContainer = document.getElementById('leaves-container');
const checkinsContainer = document.getElementById('checkins-container');
const calendarContainer = document.getElementById('calendar-container');
const calendarMonthSelect = document.getElementById('calendar-month-select');
const refreshCalendarBtn = document.getElementById('refresh-calendar-btn');

// Employee UI Elements
const userStatusDot = document.getElementById('user-status-dot');
const userStatusText = document.getElementById('user-status-text');
const checkinBtn = document.getElementById('checkin-btn');
const checkoutBtn = document.getElementById('checkout-btn');
const terminalLocation = document.getElementById('terminal-location');
const leaveForm = document.getElementById('leave-form');
const leaveSuccessMsg = document.getElementById('leave-success');
const leaveErrorMsg = document.getElementById('leave-error');
const myLeavesContainer = document.getElementById('my-leaves-container');
const myAttendanceContainer = document.getElementById('my-attendance-container');

// Profile Modal Elements
const profileDetailsModal = document.getElementById('profile-details-modal');
const viewFullProfileBtn = document.getElementById('view-full-profile-btn');
const closeProfileModalBtn = document.getElementById('close-profile-modal-btn');

// App Initialization
document.addEventListener('DOMContentLoaded', () => {
    if (authToken && currentUser) {
        showDashboard();
    } else {
        showLogin();
    }
});

// Login Handler
loginForm.addEventListener('submit', async (e) => {
    e.preventDefault();
    loginError.textContent = '';
    
    const username = usernameInput.value.trim();
    const password = passwordInput.value;
    
    try {
        const response = await fetch('/api/auth/login', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ username, password })
        });
        
        if (!response.ok) {
            const data = await response.json().catch(() => ({}));
            throw new Error(data.message || 'Authentication failed. Please check credentials.');
        }
        
        const data = await response.json();
        
        authToken = data.token;
        currentUser = {
            id: data.userId,
            email: data.email,
            role: data.role,
            firstName: data.firstName,
            lastName: data.lastName
        };
        
        localStorage.setItem('token', authToken);
        localStorage.setItem('user', JSON.stringify(currentUser));
        
        showDashboard();
    } catch (err) {
        loginError.textContent = err.message;
    }
});

// Logout Handler
logoutBtn.addEventListener('click', () => {
    localStorage.removeItem('token');
    localStorage.removeItem('user');
    authToken = '';
    currentUser = null;
    if (hubConnection) {
        hubConnection.stop();
    }
    stopWorkTimer();
    showLogin();
});

// Audit Refresh and Filter Handlers
const refreshAuditBtn = document.getElementById('refresh-audit-btn');
if (refreshAuditBtn) {
    refreshAuditBtn.addEventListener('click', loadAllLeavesAudit);
}
const leaveAuditSearch = document.getElementById('leave-audit-search');
if (leaveAuditSearch) {
    leaveAuditSearch.addEventListener('input', renderLeavesAuditList);
}
const leaveAuditStatusFilter = document.getElementById('leave-audit-status-filter');
if (leaveAuditStatusFilter) {
    leaveAuditStatusFilter.addEventListener('change', renderLeavesAuditList);
}
const leaveAuditTypeFilter = document.getElementById('leave-audit-type-filter');
if (leaveAuditTypeFilter) {
    leaveAuditTypeFilter.addEventListener('change', renderLeavesAuditList);
}

async function loadAllLeavesAudit() {
    const tableBody = document.getElementById('audit-table-body');
    tableBody.innerHTML = '<tr><td colspan="5" class="loading" style="padding: 20px; text-align: center;">Loading audit logs...</td></tr>';
    
    try {
        const response = await fetchWithAuth('/api/leave/all');
        allLeavesAuditData = await response.json();
        renderLeavesAuditList();
    } catch (err) {
        tableBody.innerHTML = `<tr><td colspan="5" style="padding: 20px; text-align: center; color: var(--red);">${err.message}</td></tr>`;
    }
}

function renderLeavesAuditList() {
    const tableBody = document.getElementById('audit-table-body');
    if (!tableBody) return;
    tableBody.innerHTML = '';
    
    if (!allLeavesAuditData || allLeavesAuditData.length === 0) {
        tableBody.innerHTML = '<tr><td colspan="5" style="padding: 20px; text-align: center; color: var(--text-secondary);">No leave records found.</td></tr>';
        return;
    }
    
    const filterText = (document.getElementById('leave-audit-search')?.value || '').toLowerCase();
    const statusVal = document.getElementById('leave-audit-status-filter')?.value || '';
    const typeVal = document.getElementById('leave-audit-type-filter')?.value || '';
    
    const filtered = allLeavesAuditData.filter(leave => {
        const empName = (leave.employeeName || '').toLowerCase();
        const leaveType = (leave.leaveType || '').toLowerCase();
        const leaveStatus = (leave.status || '').toLowerCase();
        
        const matchText = empName.includes(filterText);
        const matchStatus = !statusVal || leaveStatus.startsWith(statusVal.toLowerCase()) || (statusVal === 'Pending' && leaveStatus.startsWith('pending'));
        const matchType = !typeVal || leaveType.replace(/\s+/g, '').toLowerCase() === typeVal.replace(/\s+/g, '').toLowerCase();
        
        return matchText && matchStatus && matchType;
    });
    
    if (filtered.length === 0) {
        tableBody.innerHTML = '<tr><td colspan="5" style="padding: 20px; text-align: center; color: var(--text-secondary);">No matching leave records found.</td></tr>';
        return;
    }
    
    filtered.forEach(leave => {
        const tr = document.createElement('tr');
        tr.style.borderBottom = '1px solid rgba(255,255,255,0.05)';
        
        let statusClass = '';
        if (leave.status === 'Approved') statusClass = 'status-badge-approved';
        else if (leave.status === 'Rejected') statusClass = 'status-badge-rejected';
        else statusClass = 'status-badge-pending';
        
        let actionedByText = '<span style="color: var(--text-secondary)">Pending</span>';
        if (leave.actionedBy) {
            if (leave.status === 'Approved') actionedByText = `Approved by ${leave.actionedBy}`;
            else if (leave.status === 'Rejected') actionedByText = `Rejected by ${leave.actionedBy}`;
            else actionedByText = `Actioned by ${leave.actionedBy}`;
        }
        
        tr.innerHTML = `
            <td style="padding: 12px; font-weight: 500;">${leave.employeeName}</td>
            <td style="padding: 12px;">
                <span style="font-size: 0.8rem; background: var(--primary-glow); color: #c084fc; padding: 2px 8px; border-radius: 20px; border: 1px solid rgba(139, 92, 246, 0.2);">${leave.leaveType}</span>
                ${leave.attachmentPath ? `<a href="${leave.attachmentPath}" target="_blank" style="color: var(--accent); margin-left: 8px; font-size: 0.85rem;" title="View Attachment">📎</a>` : ''}
            </td>
            <td style="padding: 12px; font-size: 0.85rem; color: var(--text-secondary);">
                ${formatDateIst(parseUtcDate(leave.startDate))} - ${formatDateIst(parseUtcDate(leave.endDate))}
            </td>
            <td style="padding: 12px;">
                <span class="${statusClass}" style="font-size: 0.75rem; font-weight: 600; padding: 3px 8px; border-radius: 20px;">${leave.status}</span>
            </td>
            <td style="padding: 12px; font-size: 0.85rem;">${actionedByText}</td>
        `;
        tableBody.appendChild(tr);
    });
}

async function loadDirectory() {
    directoryLoading.classList.remove('hidden');
    directoryError.classList.add('hidden');
    directoryCardsContainer.innerHTML = '';
    
    try {
        const showLeaveBadge = (currentUser?.role === 'Admin' || currentUser?.role === 'Manager' || currentUser?.role === 'HR');
        if (showLeaveBadge && (!calendarLeaves || calendarLeaves.length === 0)) {
            await fetchCurrentMonthApprovedLeaves();
        }

        const response = await fetchWithAuth('/api/employee');
        if (!response.ok) throw new Error('Failed to load directory data.');
        
        directoryEmployees = await response.json();
        directoryLoading.classList.add('hidden');
        
        if (!directoryEmployees || directoryEmployees.length === 0) {
            directoryError.classList.remove('hidden');
            directoryError.textContent = 'No employees found.';
            return;
        }
        
        renderDirectoryList();
        
    } catch (err) {
        directoryLoading.classList.add('hidden');
        directoryError.classList.remove('hidden');
        directoryError.textContent = err.message;
    }
}

function renderDirectoryList() {
    if (!directoryCardsContainer) return;
    directoryCardsContainer.innerHTML = '';
    
    const filterText = (document.getElementById('directory-search')?.value || '').toLowerCase();
    const showLeaveBadge = (currentUser?.role === 'Admin' || currentUser?.role === 'Manager' || currentUser?.role === 'HR');
    
    const filtered = directoryEmployees.filter(emp => {
        const fullName = `${emp.firstName || ''} ${emp.lastName || ''}`.toLowerCase();
        const email = (emp.email || '').toLowerCase();
        const dept = (emp.departmentName || '').toLowerCase();
        const role = (emp.role || '').toLowerCase();
        return fullName.includes(filterText) || 
               email.includes(filterText) || 
               dept.includes(filterText) || 
               role.includes(filterText);
    });
    
    if (filtered.length === 0) {
        directoryCardsContainer.innerHTML = '<div style="grid-column: 1 / -1; text-align: center; padding: 40px; color: var(--text-secondary);">No employees found matching your search.</div>';
        return;
    }
    
    filtered.forEach(emp => {
        const initials = (emp.firstName[0] + (emp.lastName ? emp.lastName[0] : '')).toUpperCase();
        const profileImgUrl = getProfileImageUrl(emp);
        const avatarContent = profileImgUrl
            ? `<img src="${profileImgUrl}" alt="${emp.firstName}" style="width: 100%; height: 100%; object-fit: cover; border-radius: 50%;" onerror="this.parentElement.textContent='${initials}'">`
            : initials;

        const onLeave = showLeaveBadge && isEmployeeOnLeaveToday(emp.id);
        const card = document.createElement('div');
        card.className = 'employee-card glass-card';
        card.style.cssText = 'padding: 20px; display: flex; align-items: center; gap: 16px; transition: transform 0.2s, box-shadow 0.2s; cursor: pointer;';
        card.onclick = () => window.openEmployeeDetails(emp.id);
        
        let experienceText = 'N/A';
        if (emp.dateJoined) {
            const joined = new Date(emp.dateJoined);
            if (!isNaN(joined)) {
                const now = new Date();
                let years = now.getFullYear() - joined.getFullYear();
                let months = now.getMonth() - joined.getMonth();
                if (months < 0) {
                    years--;
                    months += 12;
                }
                if (years === 0 && months === 0) experienceText = 'Just joined';
                else if (years === 0) experienceText = `${months} month${months > 1 ? 's' : ''}`;
                else if (months === 0) experienceText = `${years} year${years > 1 ? 's' : ''}`;
                else experienceText = `${years} yr${years > 1 ? 's' : ''}, ${months} mo${months > 1 ? 's' : ''}`;
            }
        }

        card.innerHTML = `
            <div class="emp-avatar" style="width: 64px; height: 64px; border-radius: 50%; background: linear-gradient(135deg, var(--primary), var(--accent)); display: flex; align-items: center; justify-content: center; font-size: 1.5rem; font-weight: 600; color: white; flex-shrink: 0; overflow: hidden;">
                ${avatarContent}
            </div>
            <div class="emp-info">
                <h3 style="margin: 0 0 4px 0; font-size: 1.2rem; color: var(--text-primary);">${emp.firstName} ${emp.lastName || ''} ${onLeave ? '<span style="color: var(--orange); font-size: 0.8rem; margin-left: 5px; font-weight: 500;">🌴 On Leave Today</span>' : ''}</h3>
                <p style="margin: 0; font-size: 0.9rem; color: var(--text-secondary);">💼 ${emp.designation || 'No designation'}</p>
                <p style="margin: 4px 0 0 0; font-size: 0.9rem; color: var(--text-secondary);">✉️ ${emp.email || 'No email'}</p>
                <p style="margin: 4px 0 0 0; font-size: 0.9rem; color: var(--text-secondary);">📞 ${emp.mobileNumber || 'No phone number'}</p>
                <p style="margin: 4px 0 0 0; font-size: 0.9rem; color: var(--text-secondary);">🏢 ${emp.departmentName || 'General'}</p>
                <p style="margin: 4px 0 0 0; font-size: 0.9rem; color: var(--primary); font-weight: 500;">⏱️ Experience: ${experienceText}</p>
                <div class="emp-role" style="display: inline-block; margin-top: 8px; padding: 4px 10px; border-radius: 12px; font-size: 0.8rem; font-weight: 500; background: var(--primary-glow); color: #d8b4fe;">${emp.role || 'Employee'}</div>
            </div>
        `;
        
        card.addEventListener('mouseenter', () => {
            card.style.transform = 'translateY(-4px)';
            card.style.boxShadow = '0 12px 40px rgba(139, 92, 246, 0.2)';
            card.style.borderColor = 'var(--primary)';
        });
        card.addEventListener('mouseleave', () => {
            card.style.transform = 'none';
            card.style.boxShadow = '0 8px 32px 0 rgba(0, 0, 0, 0.37)';
            card.style.borderColor = 'var(--border-color)';
        });
        
        directoryCardsContainer.appendChild(card);
    });
}

// Global function to open employee details in the modal
window.openEmployeeDetails = async (empId, loadAll = false) => {
    const profileDetailsModal = document.getElementById('profile-details-modal');
    if (!profileDetailsModal) return;
    
    profileDetailsModal.classList.remove('hidden');
    const detailsContainer = document.getElementById('extended-profile-details');
    detailsContainer.innerHTML = '<div class="loading" style="grid-column: 1 / -1; text-align: center;">Loading detailed attributes...</div>';
    
    try {
        const empRes = await fetchWithAuth(`/api/employee/${empId}`);
        if (!empRes.ok) throw new Error('Failed to fetch employee details');
        const emp = await empRes.json();
        
        if (!emp) {
            detailsContainer.innerHTML = '<div style="color: #ff5252; grid-column: 1 / -1; text-align: center;">Employee not found.</div>';
            return;
        }

        let attendanceHistory = [];
        let leaveHistory = [];
        
        const canViewHistory = (currentUser?.role === 'Admin' || currentUser?.role === 'Manager' || currentUser?.role === 'HR' || currentUser?.id == empId);
        
        if (canViewHistory) {
            try {
                const attUrl = loadAll ? `/api/attendance/employee/${empId}/history?startDate=2000-01-01` : `/api/attendance/employee/${empId}/history`;
                const [attRes, leaveRes] = await Promise.all([
                    fetchWithAuth(attUrl).catch(() => ({ok: false})),
                    fetchWithAuth(`/api/leave/employee/${empId}/history`).catch(() => ({ok: false}))
                ]);
                
                if (attRes && attRes.ok) {
                    attendanceHistory = await attRes.json();
                }
                if (leaveRes && leaveRes.ok) {
                    leaveHistory = await leaveRes.json();
                }
            } catch (e) {
                console.warn("Could not fetch history:", e);
            }
        }
        
        let attHtml = '';
        if (attendanceHistory.length === 0) {
            attHtml = '<p style="color: var(--text-secondary); grid-column: 1/-1;">No recent attendance records found.</p>';
        } else {
            const displayRecords = loadAll ? attendanceHistory : attendanceHistory.slice(0, 5);
            attHtml = `
            <div style="grid-column: 1 / -1; overflow-x: auto;">
                <table class="data-table" style="width: 100%; border-collapse: collapse; margin-top: 10px;">
                    <thead>
                        <tr style="border-bottom: 1px solid var(--border-color); text-align: left;">
                            <th style="padding: 10px; color: var(--text-secondary);">Date</th>
                            <th style="padding: 10px; color: var(--text-secondary);">Check In</th>
                            <th style="padding: 10px; color: var(--text-secondary);">Check Out</th>
                            <th style="padding: 10px; color: var(--text-secondary);">Status</th>
                        </tr>
                    </thead>
                    <tbody>
                        ${displayRecords.map(a => `
                            <tr style="border-bottom: 1px solid rgba(255,255,255,0.05);">
                                <td style="padding: 10px;">${new Date(a.checkInTime).toLocaleDateString()}</td>
                                <td style="padding: 10px;">
                                    ${a.checkInSelfieUrl ? `<img src="${resolveImageSrc(a.checkInSelfieUrl)}" onclick="viewImageModal('${resolveImageSrc(a.checkInSelfieUrl)}', 'Check-In Selfie', '${new Date(a.checkInTime).toLocaleString()}', '${(a.checkInAddress || '').replace(/'/g, "\\'")}', '${a.checkInLatitude}', '${a.checkInLongitude}')" style="width: 24px; height: 24px; border-radius: 50%; object-fit: cover; vertical-align: middle; margin-right: 5px; cursor: pointer;" title="Check-in Photo"/>` : ''}
                                    ${a.checkOutSelfieUrl ? `<img src="${resolveImageSrc(a.checkOutSelfieUrl)}" onclick="viewImageModal('${resolveImageSrc(a.checkOutSelfieUrl)}', 'Check-Out Selfie', '${a.checkOutTime ? new Date(a.checkOutTime).toLocaleString() : ''}', '${(a.checkOutAddress || '').replace(/'/g, "\\'")}', '${a.checkOutLatitude}', '${a.checkOutLongitude}')" style="width: 24px; height: 24px; border-radius: 50%; object-fit: cover; vertical-align: middle; margin-right: 5px; cursor: pointer;" title="Check-out Photo"/>` : ''}
                                    ${new Date(a.checkInTime).toLocaleTimeString([], {hour: '2-digit', minute:'2-digit'})}
                                    <div style="font-size: 0.75rem; color: var(--text-secondary); margin-top: 4px;">${a.checkInAddress || ''} ${createMapsLink(a.checkInAddress)}</div>
                                </td>
                                <td style="padding: 10px;">
                                    ${a.checkOutSelfieUrl ? `<img src="${resolveImageSrc(a.checkOutSelfieUrl)}" style="width: 24px; height: 24px; border-radius: 50%; object-fit: cover; vertical-align: middle; margin-right: 5px;" title="Check-out Photo"/>` : ''}
                                    ${a.checkOutTime ? new Date(a.checkOutTime).toLocaleTimeString([], {hour: '2-digit', minute:'2-digit'}) : '-'}
                                </td>
                                <td style="padding: 10px;"><span class="status-badge ${(a.status || '').toLowerCase()}">${a.status || ''}</span></td>
                            </tr>
                        `).join('')}
                    </tbody>
                </table>
                ${!loadAll && attendanceHistory.length > 5 ? `<button class="btn secondary-btn" style="width: auto; padding: 6px 12px; font-size: 0.8rem; margin-top: 10px; display: block; margin-left: auto; margin-right: auto;" onclick="window.openEmployeeDetails('${empId}', true)">Load All Logs</button>` : ''}
            </div>`;
        }

        let leaveHtml = '';
        if (leaveHistory.length === 0) {
            leaveHtml = '<p style="color: var(--text-secondary); grid-column: 1/-1;">No leave records found.</p>';
        } else {
            const displayLeaves = loadAll ? leaveHistory : leaveHistory.slice(0, 5);
            leaveHtml = `
            <div style="grid-column: 1 / -1; overflow-x: auto;">
                <table class="data-table" style="width: 100%; border-collapse: collapse; margin-top: 10px;">
                    <thead>
                        <tr style="border-bottom: 1px solid var(--border-color); text-align: left;">
                            <th style="padding: 10px; color: var(--text-secondary);">Leave Type</th>
                            <th style="padding: 10px; color: var(--text-secondary);">From</th>
                            <th style="padding: 10px; color: var(--text-secondary);">To</th>
                            <th style="padding: 10px; color: var(--text-secondary);">Status</th>
                        </tr>
                    </thead>
                    <tbody>
                        ${displayLeaves.map(l => `
                            <tr style="border-bottom: 1px solid rgba(255,255,255,0.05);">
                                <td style="padding: 10px;">
                                    ${l.leaveType}
                                    ${l.attachmentPath ? `<a href="${l.attachmentPath}" target="_blank" style="color: var(--accent); margin-left: 8px; font-size: 0.85rem;" title="View Attachment">📎</a>` : ''}
                                </td>
                                <td style="padding: 10px;">${new Date(l.startDate).toLocaleDateString()}</td>
                                <td style="padding: 10px;">${new Date(l.endDate).toLocaleDateString()}</td>
                                <td style="padding: 10px;"><span class="status-badge ${(l.status || '').toLowerCase()}">${l.status || ''}</span></td>
                            </tr>
                        `).join('')}
                    </tbody>
                </table>
                ${!loadAll && leaveHistory.length > 5 ? `<button class="btn secondary-btn" style="width: auto; padding: 6px 12px; font-size: 0.8rem; margin-top: 10px; display: block; margin-left: auto; margin-right: auto;" onclick="window.openEmployeeDetails('${empId}', true)">Load All Leaves</button>` : ''}
            </div>`;
        }
        
        let leaveBalanceHtml = '';
        if (emp.totalLeaves !== undefined || emp.TotalLeaves !== undefined) {
            const tot = emp.totalLeaves !== undefined ? emp.totalLeaves : emp.TotalLeaves;
            const usd = emp.usedLeaves !== undefined ? emp.usedLeaves : emp.UsedLeaves;
            const rem = emp.remainingLeaves !== undefined ? emp.remainingLeaves : emp.RemainingLeaves;
            const pend = emp.pendingRequests !== undefined ? emp.pendingRequests : emp.PendingRequests;
            
            leaveBalanceHtml = `
            <div class="leave-balance-cards glass-card" style="grid-column: 1 / -1; margin-bottom: 10px; display: grid; grid-template-columns: repeat(4, 1fr); gap: 10px; justify-content: space-around; text-align: center; background: rgba(0,0,0,0.2); padding: 15px; border-radius: 8px; border: 1px solid var(--border-color);">
                <div>
                    <div style="font-size: 1.5rem; font-weight: 700; color: var(--green);">${tot}</div>
                    <div style="font-size: 0.8rem; color: var(--text-secondary);">Total Leaves</div>
                </div>
                <div>
                    <div style="font-size: 1.5rem; font-weight: 700; color: var(--orange);">${usd}</div>
                    <div style="font-size: 0.8rem; color: var(--text-secondary);">Used Leaves</div>
                </div>
                <div>
                    <div style="font-size: 1.5rem; font-weight: 700; color: var(--primary);">${rem}</div>
                    <div style="font-size: 0.8rem; color: var(--text-secondary);">Remaining Leaves</div>
                </div>
                <div>
                    <div style="font-size: 1.5rem; font-weight: 700; color: var(--danger);">${pend || 0}</div>
                    <div style="font-size: 0.8rem; color: var(--text-secondary);">Pending Requests</div>
                </div>
            </div>`;
        }

        detailsContainer.innerHTML = `
            <div style="grid-column: 1 / -1; display: flex; align-items: center; gap: 20px; margin-bottom: 20px;">
                <div style="width: 80px; height: 80px; border-radius: 50%; background: var(--primary-glow); display: flex; align-items: center; justify-content: center; font-size: 2.5rem; color: white; overflow: hidden; flex-shrink: 0;">
                    ${(() => { const _u = getProfileImageUrl(emp); const _i = (emp.firstName[0] + (emp.lastName ? emp.lastName[0] : '')).toUpperCase(); return _u ? `<img src="${_u}" style="width:100%;height:100%;object-fit:cover;" onerror="this.parentElement.textContent='${_i}'">` : _i; })()}
                </div>
                <div>
                    <h2 style="margin: 0; font-size: 1.8rem; color: var(--text-primary);">${emp.firstName} ${emp.lastName || ''}</h2>
                    <p style="margin: 5px 0 0 0; color: var(--primary); font-weight: bold; font-size: 1.1rem;">${emp.role || 'Employee'}</p>
                </div>
            </div>
            
            ${leaveBalanceHtml}
            
            <div class="glass-card" style="padding: 15px; border: 1px solid var(--border-color);">
                <p style="color: var(--text-secondary); margin: 0 0 5px 0; font-size: 0.8rem; text-transform: uppercase;">Designation</p>
                <p style="margin: 0; font-size: 1.1rem;">${emp.designation || 'N/A'}</p>
            </div>
            <div class="glass-card" style="padding: 15px; border: 1px solid var(--border-color);">
                <p style="color: var(--text-secondary); margin: 0 0 5px 0; font-size: 0.8rem; text-transform: uppercase;">Department</p>
                <p style="margin: 0; font-size: 1.1rem;">${emp.departmentName || 'N/A'}</p>
            </div>
            <div class="glass-card" style="padding: 15px; border: 1px solid var(--border-color);">
                <p style="color: var(--text-secondary); margin: 0 0 5px 0; font-size: 0.8rem; text-transform: uppercase;">Email</p>
                <p style="margin: 0; font-size: 1.1rem; word-break: break-all;">${emp.email || 'N/A'}</p>
            </div>
            <div class="glass-card" style="padding: 15px; border: 1px solid var(--border-color);">
                <p style="color: var(--text-secondary); margin: 0 0 5px 0; font-size: 0.8rem; text-transform: uppercase;">Phone</p>
                <p style="margin: 0; font-size: 1.1rem;">${emp.phoneNumber || 'N/A'}</p>
            </div>
            
            ${canViewHistory ? `
            <div class="glass-card" style="padding: 15px; border: 1px solid var(--border-color);">
                <p style="color: var(--text-secondary); margin: 0 0 5px 0; font-size: 0.8rem; text-transform: uppercase;">Joined Date</p>
                <p style="margin: 0; font-size: 1.1rem;">${emp.dateJoined ? new Date(emp.dateJoined).toLocaleDateString() : 'Unknown'}</p>
            </div>
            
            <h3 style="grid-column: 1 / -1; margin-top: 20px; border-bottom: 1px solid var(--border-color); padding-bottom: 10px;">Recent Attendance</h3>
            ${attHtml}

            <h3 style="grid-column: 1 / -1; margin-top: 20px; border-bottom: 1px solid var(--border-color); padding-bottom: 10px;">Leave History</h3>
            ${leaveHtml}
            
            ${(() => {
                const skipKeys = ['firstName', 'lastName', 'email', 'phoneNumber', 'phone', 'departmentName', 'designation', 'dateJoined', 'joinedDate', 'role', 'id', 'Id', 'isActive', 'totalLeaves', 'usedLeaves', 'remainingLeaves', 'pendingRequests', 'profilePictureUrl', 'GeofenceLatitude', 'GeofenceLongitude', 'GeofenceRadiusInMeters', 'TotalLeaves', 'UsedLeaves', 'RemainingLeaves', 'PendingRequests'];
                const extraKeys = Object.keys(emp).filter(k => !skipKeys.includes(k) && typeof emp[k] !== 'object');
                if (extraKeys.length > 0) {
                    return `
                    <h3 style="grid-column: 1 / -1; margin-top: 20px; border-bottom: 1px solid var(--border-color); padding-bottom: 10px;">Additional Registration Details</h3>
                    <div style="grid-column: 1 / -1; display: grid; grid-template-columns: 1fr 1fr; gap: 10px;">
                        ${extraKeys.map(k => `
                            <div class="glass-card" style="padding: 10px; border: 1px solid var(--border-color);">
                                <p style="color: var(--text-secondary); margin: 0 0 5px 0; font-size: 0.75rem; text-transform: uppercase;">${k}</p>
                                <p style="margin: 0; font-size: 0.95rem; word-break: break-all;">${emp[k]}</p>
                            </div>
                        `).join('')}
                    </div>
                    `;
                }
                return '';
            })()}
            ` : ''}
        `;
    } catch (e) {
        console.error(e);
        detailsContainer.innerHTML = '<div style="color: #ff5252; grid-column: 1 / -1; text-align: center;">Error loading details. Check console for more info.</div>';
    }
};

// Show/Hide Sections
function showLogin() {
    authSection.classList.remove('hidden');
    dashboardSection.classList.add('hidden');
}

async function showDashboard() {
    authSection.classList.add('hidden');
    dashboardSection.classList.remove('hidden');
    
    loadLeaveTypes(); // Fetch and populate leave types dynamically
    loadHolidays();   // Fetch and populate upcoming holidays    
    // Update User Info Card
    profileName.textContent = `${currentUser.firstName} ${currentUser.lastName}`;
    profileRole.textContent = currentUser.role;
    userAvatar.textContent = currentUser.firstName.charAt(0);
    
    // Initialize Sidebar Navigation
    const sidebarNav = document.getElementById('sidebar-nav');
    const sidebarLinks = document.getElementById('sidebar-links-container');
    sidebarNav.classList.remove('hidden');
    sidebarLinks.innerHTML = '';
    
    // Default page to show first
    let defaultPage = '';
    
    // Reset admin panel visibility (hide by default)
    document.getElementById('admin-send-notification-panel').style.display = 'none';

    if (typeof updateNotificationBadge === 'function') {
        updateNotificationBadge();
    }
    
    // Set up role-specific UI and navigation
    if (currentUser.role === 'Admin' || currentUser.role === 'HR') {
        sidebarLinks.innerHTML = `
            <button class="sidebar-btn" onclick="switchPage('admin-grid', this)"><span class="sidebar-icon">📊</span> Dashboard</button>
            <button class="sidebar-btn" onclick="switchPage('directory-grid', this)"><span class="sidebar-icon">👥</span> Employees</button>
            <button class="sidebar-btn" onclick="switchPage('audit-grid', this)"><span class="sidebar-icon">📑</span> All Leaves</button>
            <button class="sidebar-btn" onclick="switchPage('notifications-grid', this)"><span class="sidebar-icon">🔔</span> Notifications <span class="notif-badge-counter hidden" style="background:var(--red); color:white; border-radius:12px; padding:2px 6px; font-size:0.75rem; margin-left:8px; font-weight:bold; display:none;">0</span></button>
        `;
        
        defaultPage = 'admin-grid';
        
        // Initialize Admin components
        document.getElementById('admin-send-notification-panel').style.display = 'block';
        initMap();
        await refreshAdminData();
        connectSignalR();
    } else if (currentUser.role === 'Manager') {
        sidebarLinks.innerHTML = `
            <button class="sidebar-btn" onclick="switchPage('manager-grid', this)"><span class="sidebar-icon">📊</span> Team Dashboard</button>
            <button class="sidebar-btn" onclick="switchPage('employee-grid', this)"><span class="sidebar-icon">🏠</span> Home</button>
            <button class="sidebar-btn" onclick="switchPage('directory-grid', this)"><span class="sidebar-icon">👥</span> Directory</button>
            <button class="sidebar-btn" onclick="openApplyLeaveModal()"><span class="sidebar-icon">📝</span> Apply Leave</button>
            <button class="sidebar-btn" onclick="switchPage('notifications-grid', this)"><span class="sidebar-icon">🔔</span> Notifications <span class="notif-badge-counter hidden" style="background:var(--red); color:white; border-radius:12px; padding:2px 6px; font-size:0.75rem; margin-left:8px; font-weight:bold; display:none;">0</span></button>
        `;
        
        defaultPage = 'manager-grid';
        document.getElementById('admin-send-notification-panel').style.display = 'block';
        await refreshManagerData();
        await refreshEmployeeData();
    } else {
        sidebarLinks.innerHTML = `
            <button class="sidebar-btn" onclick="switchPage('employee-grid', this)"><span class="sidebar-icon">🏠</span> Home</button>
            <button class="sidebar-btn" onclick="switchPage('directory-grid', this)"><span class="sidebar-icon">👥</span> Directory</button>
            <button class="sidebar-btn" onclick="openApplyLeaveModal()"><span class="sidebar-icon">📝</span> Apply Leave</button>
            <button class="sidebar-btn" onclick="switchPage('notifications-grid', this)"><span class="sidebar-icon">🔔</span> Notifications <span class="notif-badge-counter hidden" style="background:var(--red); color:white; border-radius:12px; padding:2px 6px; font-size:0.75rem; margin-left:8px; font-weight:bold; display:none;">0</span></button>
        `;
        
        defaultPage = 'employee-grid';
        await refreshEmployeeData();
    }
    
    // Click the first sidebar link to activate default page
    const firstLink = sidebarLinks.querySelector('.sidebar-btn');
    if (firstLink) {
        firstLink.click();
    }
}

// Global SPA Router Function
window.switchPage = (pageId, btnElement) => {
    // Hide all pages
    document.querySelectorAll('.page-view').forEach(p => p.classList.add('hidden'));
    
    // Show selected page
    document.getElementById(pageId).classList.remove('hidden');
    
    // Update active state on sidebar
    document.querySelectorAll('.sidebar-btn').forEach(b => b.classList.remove('active'));
    if (btnElement) {
        btnElement.classList.add('active');
    }
    
    // Manage auto-refresh for active dashboard grids
    startAutoRefresh(pageId);
    
    // Page specific loading logic
    if (pageId === 'directory-grid') {
        loadDirectory();
    } else if (pageId === 'audit-grid') {
        loadAllLeavesAudit();
    } else if (pageId === 'admin-grid' && map) {
        // Fix for Leaflet map not rendering properly when container is initially hidden
        setTimeout(() => {
            map.invalidateSize();
        }, 100);
    }
};

// Initialize Leaflet Map
function initMap() {
    if (map) return;
    
    // Center initially on default location (Silicon Valley - 37.7749, -122.4194)
    map = L.map('map').setView([37.7749, -122.4194], 13);
    
    // Use dark mode tile layer (CartoDB Dark Matter)
    L.tileLayer('https://{s}.basemaps.cartocdn.com/dark_all/{z}/{x}/{y}{r}.png', {
        attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors &copy; <a href="https://carto.com/attributions">CARTO</a>',
        subdomains: 'abcd',
        maxZoom: 20
    }).addTo(map);
}

// Fetch helper with Auth headers
async function fetchWithAuth(url, options = {}) {
    // Auto-set Content-Type for requests with a body
    const method = (options.method || 'GET').toUpperCase();
    if (options.body && !options.headers?.['Content-Type']) {
        options.headers = { 'Content-Type': 'application/json', ...options.headers };
    }
    options.headers = {
        ...options.headers,
        'Authorization': `Bearer ${authToken}`
    };
    const response = await fetch(url, options);
    if (response.status === 401) {
        logoutBtn.click();
        throw new Error('Session expired.');
    }
    if (!response.ok) {
        let msg = `HTTP Error ${response.status}`;
        try {
            const errBody = await response.json();
            if (errBody && errBody.message) msg = errBody.message;
        } catch(e) {}
        throw new Error(msg);
    }
    
    // Catch 204 No Content
    if (response.status === 204) {
        return { ok: true, status: 204, json: async () => ([]) };
    }
    
    return response;
}

// Get Browser GPS Coordinate
function getCoordinates() {
    return new Promise((resolve) => {
        // Fallback to IP-based location if GPS fails or is blocked by non-HTTPS
        const fetchIpLocation = async () => {
            try {
                const res = await fetch('http://ip-api.com/json/');
                const data = await res.json();
                if (data && data.lat && data.lon) {
                    resolve({ lat: data.lat, lng: data.lon });
                } else {
                    resolve({ lat: 23.2505, lng: 77.4065 });
                }
            } catch (err) {
                console.warn("IP geolocation failed", err);
                resolve({ lat: 23.2505, lng: 77.4065 });
            }
        };

        if (!navigator.geolocation) {
            console.warn("Geolocation API not available. Trying IP fallback.");
            fetchIpLocation();
            return;
        }
        
        navigator.geolocation.getCurrentPosition(
            (position) => {
                resolve({ lat: position.coords.latitude, lng: position.coords.longitude });
            },
            (error) => {
                console.warn("Geolocation permission denied or timed out, using IP fallback.", error);
                fetchIpLocation();
            },
            { enableHighAccuracy: true, timeout: 5000 }
        );
    });
}

// ==========================================
// ADMIN DASHBOARD FUNCTIONS
// ==========================================

// Refresh Dashboard Data
async function refreshAdminData() {
    try {
        await fetchAndRenderCalendar();
        
        // Fetch Employees
        const empRes = await fetchWithAuth('/api/employee');
        employees = await empRes.json();
        
        // Fetch Today's Attendance
        const attRes = await fetchWithAuth('/api/attendance/today');
        todayCheckins = await attRes.json();
        
        // Fetch Pending Leaves
        const leaveRes = await fetchWithAuth('/api/leave/pending');
        pendingLeaves = await leaveRes.json();
        
        // Fetch Approved Leaves for Current Month (to determine who is on leave today)
        const now = new Date();
        const curYear = now.getFullYear();
        const curMonth = now.getMonth() + 1;
        const leavesRes = await fetchWithAuth(`/api/leave/calendar?year=${curYear}&month=${curMonth}`);
        const currentMonthLeaves = await leavesRes.json();
        
        // Filter approved leaves covering today
        const today = new Date();
        today.setHours(0,0,0,0);
        
        leavesToday = currentMonthLeaves.filter(leave => {
            const start = parseUtcDate(leave.startDate);
            const end = parseUtcDate(leave.endDate);
            if (!start || !end) return false;
            start.setHours(0,0,0,0);
            end.setHours(23,59,59,999);
            return today >= start && today <= end;
        });
        
        // Update stats
        statEmployees.textContent = employees.length;
        statActive.textContent = todayCheckins.filter(c => c.checkInTime && !c.checkOutTime).length;
        statLeaves.textContent = leavesToday.length;
        
        // Render panels
        renderEmployeeList();
        renderLeavesList();
        renderCheckinsList();
        
    } catch (err) {
        console.error('Error refreshing data:', err);
    }
}

// Render Employee List
function renderEmployeeList() {
    const filterText = employeeSearch.value.toLowerCase();
    employeeListContainer.innerHTML = '';
    
    const filteredEmployees = employees.filter(emp => {
        const name = `${emp.firstName || ''} ${emp.lastName || ''}`.toLowerCase();
        const email = (emp.email || '').toLowerCase();
        const dept = (emp.departmentName || '').toLowerCase();
        return name.includes(filterText) || email.includes(filterText) || dept.includes(filterText);
    });
    
    if (filteredEmployees.length === 0) {
        employeeListContainer.innerHTML = '<div class="loading">No employees found</div>';
        return;
    }
    
    filteredEmployees.forEach(emp => {
        const isCheckedIn = todayCheckins.some(c => c.employeeId === emp.id && !c.checkOutTime);
        const onLeave = isEmployeeOnLeaveToday(emp.id);
        const card = document.createElement('div');
        card.className = 'employee-card';
        card.innerHTML = `
            <div class="emp-avatar">${emp.firstName.charAt(0)}</div>
            <div class="emp-details">
                <span class="emp-name">${emp.firstName} ${emp.lastName} ${onLeave ? '<span style="color: var(--orange); font-size: 0.8rem; margin-left: 5px; font-weight: 500;">🌴 On Leave Today</span>' : ''}</span>
                <span class="emp-dept">${emp.departmentName}</span>
            </div>
            <span class="status-dot ${isCheckedIn ? 'status-active' : 'status-offline'}"></span>
        `;
        
        card.addEventListener('click', () => {
            document.querySelectorAll('.employee-card').forEach(c => c.classList.remove('selected'));
            card.classList.add('selected');
            
            if (emp.geofenceLatitude && emp.geofenceLongitude) {
                map.setView([emp.geofenceLatitude, emp.geofenceLongitude], 15);
                if (emp.geofenceCircle) {
                    map.removeLayer(emp.geofenceCircle);
                }
                emp.geofenceCircle = L.circle([emp.geofenceLatitude, emp.geofenceLongitude], {
                    color: '#8b5cf6',
                    fillColor: '#8b5cf6',
                    fillOpacity: 0.15,
                    radius: emp.geofenceRadiusInMeters || 100
                }).addTo(map).bindPopup(`${emp.firstName}'s Geofence`).openPopup();
            } else if (markers[emp.id]) {
                map.setView(markers[emp.id].getLatLng(), 16);
                markers[emp.id].openPopup();
            }
        });
        
        employeeListContainer.appendChild(card);
    });
}

if (employeeSearch) {
    employeeSearch.addEventListener('input', renderEmployeeList);
}

const directorySearch = document.getElementById('directory-search');
if (directorySearch) {
    directorySearch.addEventListener('input', renderDirectoryList);
}

const managerTeamSearch = document.getElementById('manager-team-search');
if (managerTeamSearch) {
    managerTeamSearch.addEventListener('input', renderManagerTeam);
}

async function loadBranchesForModal() {
    const branchSelect = document.getElementById('new-emp-BranchSelect');
    if (!branchSelect) return;
    if (branchSelect.options.length > 1) return; // already loaded
    try {
        const response = await fetch('/api/employee/branches');
        if (response.ok) {
            const branches = await response.json();
            branches.forEach(b => {
                const opt = document.createElement('option');
                opt.value = JSON.stringify({ id: b.id, branchName: b.branchName });
                opt.textContent = `${b.branchName} (ID: ${b.id})`;
                branchSelect.appendChild(opt);
            });
        }
    } catch (err) {
        console.error('Error loading branches:', err);
    }
}

// Add Employee Modal Logic
if (showAddEmployeeModalBtn) {
    showAddEmployeeModalBtn.addEventListener('click', async () => {
        addEmployeeModal.classList.remove('hidden');
        await loadBranchesForModal();
        
        // Fetch roles and populate dropdown
        try {
            const roleSelect = document.getElementById('new-emp-RoleId');
            if (roleSelect) {
                const res = await fetch('/api/Employee/roles', {
                    headers: { 'Authorization': `Bearer ${authToken}` }
                });
                if (res.ok) {
                    const roles = await res.json();
                    roleSelect.innerHTML = '<option value="">Select Role</option>';
                    roles.forEach(r => {
                        const option = document.createElement('option');
                        option.value = r.id;
                        option.textContent = r.roleName;
                        roleSelect.appendChild(option);
                    });
                }
            }
        } catch (e) {
            console.error('Error fetching roles', e);
        }
    });
}

if (closeAddEmployeeModalBtn) {
    closeAddEmployeeModalBtn.addEventListener('click', () => {
        addEmployeeModal.classList.add('hidden');
        if (addEmployeeError) addEmployeeError.classList.add('hidden');
        addEmployeeForm.reset();
    });
}

// Profile Modal Logic
if (viewFullProfileBtn) {
    viewFullProfileBtn.addEventListener('click', () => {
        profileDetailsModal.classList.remove('hidden');
    });
}

if (closeProfileModalBtn) {
    closeProfileModalBtn.addEventListener('click', () => {
        profileDetailsModal.classList.add('hidden');
    });
}

if (addEmployeeForm) {
    addEmployeeForm.addEventListener('submit', async (e) => {
        e.preventDefault();
        addEmployeeError.classList.add('hidden');
        
        const firstName = document.getElementById('new-emp-first-name').value.trim();
        const lastName = document.getElementById('new-emp-last-name').value.trim();
        const email = document.getElementById('new-emp-email').value.trim();
        const password = document.getElementById('new-emp-password').value;
        
        async function uploadFile(inputId) {
            const input = document.getElementById(inputId);
            if (!input || !input.files || input.files.length === 0) return null;
            const file = input.files[0];
            const formData = new FormData();
            formData.append('file', file);
            
            try {
                const res = await fetch('/api/upload/document', {
                    method: 'POST',
                    body: formData
                });
                if (!res.ok) throw new Error('File upload failed for ' + inputId);
                const data = await res.json();
                return data.path;
            } catch (err) {
                console.error(err);
                return null;
            }
        }

        try {
            // Upload files first
            const aadhaarPath = await uploadFile("new-emp-AadhaarPath");
            const panPath = await uploadFile("new-emp-PanPath");
            const resumePath = await uploadFile("new-emp-ResumePath");
            const tenthPath = await uploadFile("new-emp-TenthMarksheetPath");
            const twelfthPath = await uploadFile("new-emp-TwelfthMarksheetPath");
            const gradPath = await uploadFile("new-emp-GraduationMarksheetPath");
            const addPath = await uploadFile("new-emp-AdditionalCertificatePath");

            const response = await fetch('/api/Auth/register', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({
                    firstName,
                    lastName,
                    email,
                    username: document.getElementById("new-emp-username")?.value || null,
                    password,
                    role: "Employee",
                    departmentId: null,
                    WorkLocation: parseInt(document.getElementById("new-emp-WorkLocation").value) || 0,
                EmployeeCode: document.getElementById("new-emp-EmployeeCode").value || null,
                OfficerFullName: document.getElementById("new-emp-OfficerFullName").value || null,
                Designation: document.getElementById("new-emp-Designation").value || null,
                RoleId: document.getElementById("new-emp-RoleId").value ? parseInt(document.getElementById("new-emp-RoleId").value) : null,
                DepartmentName: document.getElementById("new-emp-DepartmentName").value || null,
                SectionName: document.getElementById("new-emp-SectionName").value || null,
                ManagerName: document.getElementById("new-emp-ManagerName").value || null,
                ManagerId: document.getElementById("new-emp-ManagerId").value || null,
                MobileNumber: document.getElementById("new-emp-MobileNumber").value || null,
                Fax: document.getElementById("new-emp-Fax").value || null,
                BranchId: (() => {
                    const val = document.getElementById("new-emp-BranchSelect").value;
                    return val ? JSON.parse(val).id : null;
                })(),
                BranchName: (() => {
                    const val = document.getElementById("new-emp-BranchSelect").value;
                    return val ? JSON.parse(val).branchName : null;
                })(),
                CompanyId: document.getElementById("new-emp-CompanyId").value || null,
                DOJ: document.getElementById("new-emp-DOJ").value || null,
                DOB: document.getElementById("new-emp-DOB").value || null,
                Address1: document.getElementById("new-emp-Address1").value || null,
                Address2: document.getElementById("new-emp-Address2").value || null,
                MobileNumber2: document.getElementById("new-emp-MobileNumber2").value || null,
                FatherName: document.getElementById("new-emp-FatherName").value || null,
                MotherName: document.getElementById("new-emp-MotherName").value || null,
                KeyResponsibilities: document.getElementById("new-emp-KeyResponsibilities").value || null,
                AadhaarPath: aadhaarPath,
                AadhaarName: document.getElementById("new-emp-AadhaarName").value || null,
                PanPath: panPath,
                PanName: document.getElementById("new-emp-PanName").value || null,
                ResumePath: resumePath,
                ResumeName: document.getElementById("new-emp-ResumeName").value || null,
                TenthMarksheetPath: tenthPath,
                TenthMarksheetName: document.getElementById("new-emp-TenthMarksheetName").value || null,
                TwelfthMarksheetPath: twelfthPath,
                TwelfthMarksheetName: document.getElementById("new-emp-TwelfthMarksheetName").value || null,
                GraduationMarksheetPath: gradPath,
                GraduationMarksheetName: document.getElementById("new-emp-GraduationMarksheetName").value || null,
                AdditionalCertificatePath: addPath,
                AdditionalCertificateNames: document.getElementById("new-emp-AdditionalCertificateNames").value || null,
})
            });
            
            if (!response.ok) {
                const data = await response.json().catch(() => ({}));
                throw new Error(data.message || 'Failed to add employee.');
            }
            
            // Success
            addEmployeeModal.classList.add('hidden');
            addEmployeeForm.reset();
            await refreshAdminData();
        } catch (err) {
            addEmployeeError.textContent = err.message;
            addEmployeeError.classList.remove('hidden');
        }
    });
}

// ==========================================
// CALENDAR FUNCTIONS
// ==========================================
function initCalendarSelect() {
    if (!calendarMonthSelect) return;
    if (calendarMonthSelect.options.length > 0) return; // already init

    const now = new Date();
    for (let i = -1; i < 6; i++) {
        const d = new Date(now.getFullYear(), now.getMonth() + i, 1);
        const opt = document.createElement('option');
        opt.value = `${d.getFullYear()}-${d.getMonth() + 1}`;
        opt.textContent = d.toLocaleDateString('en-US', { month: 'long', year: 'numeric' });
        if (i === 0) opt.selected = true;
        calendarMonthSelect.appendChild(opt);
    }
}

async function fetchAndRenderCalendar() {
    initCalendarSelect();
    if (!calendarContainer || !calendarMonthSelect) return;
    
    calendarContainer.innerHTML = '<div class="loading">Loading calendar...</div>';
    
    const [year, month] = calendarMonthSelect.value.split('-');
    
    try {
        const res = await fetchWithAuth(`/api/leave/calendar?year=${year}&month=${month}`);
        calendarLeaves = await res.json();
        
        renderCalendarUI(parseInt(year), parseInt(month) - 1); // JS Date month is 0-indexed
    } catch (err) {
        calendarContainer.innerHTML = `<div class="error-msg">${err.message}</div>`;
    }
}

function renderCalendarUI(year, month) {
    if (!calendarContainer) return;
    
    calendarContainer.innerHTML = '';
    
    if (calendarLeaves.length === 0) {
        calendarContainer.innerHTML = '<div style="color:var(--text-secondary); text-align:center; padding: 10px;">No approved leaves for this month.</div>';
        return;
    }
    
    const today = new Date();
    today.setHours(0,0,0,0);
    
    const todayLeaves = [];
    const otherLeaves = [];
    
    calendarLeaves.forEach(leave => {
        const start = parseUtcDate(leave.startDate);
        const end = parseUtcDate(leave.endDate);
        if (start && end) {
            start.setHours(0,0,0,0);
            end.setHours(23,59,59,999);
            if (today >= start && today <= end) {
                todayLeaves.push(leave);
            } else {
                otherLeaves.push(leave);
            }
        } else {
            otherLeaves.push(leave);
        }
    });
    
    if (todayLeaves.length > 0) {
        const todayHeader = document.createElement('div');
        todayHeader.style.cssText = 'font-weight: bold; color: var(--orange); margin: 10px 0 5px 0; font-size: 0.9rem; display: flex; align-items: center; gap: 5px;';
        todayHeader.innerHTML = '🌴 On Leave Today';
        calendarContainer.appendChild(todayHeader);
        
        todayLeaves.forEach(leave => {
            const div = document.createElement('div');
            div.className = 'glass-card';
            div.style.cssText = 'padding: 8px; border-left: 3px solid var(--orange); display: flex; justify-content: space-between; align-items: center; background: rgba(249, 115, 22, 0.1);';
            
            const start = formatDateIst(parseUtcDate(leave.startDate));
            const end = formatDateIst(parseUtcDate(leave.endDate));
            
            div.innerHTML = `
                <div>
                    <div style="font-weight:600; color:var(--text-primary);">${leave.employeeName}</div>
                    <div style="font-size:0.75rem; color:var(--text-secondary);">${leave.leaveType}</div>
                </div>
                <div style="font-size:0.8rem; text-align:right;">
                    <div>${start}</div>
                    <div>to ${end}</div>
                </div>
            `;
            calendarContainer.appendChild(div);
        });
    }
    
    if (otherLeaves.length > 0) {
        const otherHeader = document.createElement('div');
        otherHeader.style.cssText = 'font-weight: bold; color: var(--text-secondary); margin: 15px 0 5px 0; font-size: 0.9rem;';
        otherHeader.textContent = 'Other Month Leaves';
        calendarContainer.appendChild(otherHeader);
        
        otherLeaves.forEach(leave => {
            const div = document.createElement('div');
            div.className = 'glass-card';
            div.style.cssText = 'padding: 8px; border-left: 3px solid var(--primary); display: flex; justify-content: space-between; align-items: center;';
            
            const start = formatDateIst(parseUtcDate(leave.startDate));
            const end = formatDateIst(parseUtcDate(leave.endDate));
            
            div.innerHTML = `
                <div>
                    <div style="font-weight:600; color:var(--text-primary);">${leave.employeeName}</div>
                    <div style="font-size:0.75rem; color:var(--text-secondary);">${leave.leaveType}</div>
                </div>
                <div style="font-size:0.8rem; text-align:right;">
                    <div>${start}</div>
                    <div>to ${end}</div>
                </div>
            `;
            calendarContainer.appendChild(div);
        });
    }
}

if (refreshCalendarBtn) {
    refreshCalendarBtn.addEventListener('click', fetchAndRenderCalendar);
}
if (calendarMonthSelect) {
    calendarMonthSelect.addEventListener('change', fetchAndRenderCalendar);
}

// Render Leaves List
function renderLeavesList() {
    leavesContainer.innerHTML = '';
    
    if (pendingLeaves.length === 0) {
        leavesContainer.innerHTML = '<div class="loading">No pending leave requests</div>';
        return;
    }
    
    pendingLeaves.forEach(leave => {
        const card = document.createElement('div');
        card.className = 'leave-card';
        
        const startDate = formatDateIst(new Date(leave.startDate));
        const endDate = formatDateIst(new Date(leave.endDate));
        
        card.innerHTML = `
            <div class="leave-info">
                <span class="leave-emp">${leave.employeeName}</span>
                <span class="leave-type">${leave.leaveType}</span>
            </div>
            <div class="leave-dates">${startDate} - ${endDate}</div>
            <div class="leave-reason">"${leave.reason}"</div>
            ${leave.attachmentPath ? `<div class="leave-attachment" style="margin-bottom: 10px; font-size: 0.8rem;"><a href="${leave.attachmentPath}" target="_blank" style="color: var(--primary); text-decoration: underline; display: inline-flex; align-items: center; gap: 4px;">📎 View Attachment</a></div>` : ''}
            <div class="leave-actions">
                <button class="approve-btn" onclick="actionLeave('${leave.id}', true)">Approve</button>
                <button class="reject-btn" onclick="actionLeave('${leave.id}', false)">Reject</button>
            </div>
        `;
        
        leavesContainer.appendChild(card);
    });
}

// Action Leave Request (Approve/Reject)
window.actionLeave = async (leaveId, approve) => {
    let rejectionReason = null;
    if (!approve) {
        rejectionReason = prompt("Please enter the reason for rejection (optional):");
    }
    
    try {
        const response = await fetchWithAuth('/api/leave/action', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                leaveRequestId: leaveId,
                approve,
                rejectionReason
            })
        });
        
        if (response.ok) {
            if (currentUser.role === 'Manager') {
                await refreshManagerData();
            } else {
                await refreshAdminData();
            }
        } else {
            const data = await response.json();
            alert(data.message || 'Failed to action leave request.');
        }
    } catch (err) {
        console.error('Error actioning leave request:', err);
    }
};

// Render Today's Attendance Logs
function renderCheckinsList() {
    checkinsContainer.innerHTML = '';
    
    if (todayCheckins.length === 0 && leavesToday.length === 0) {
        checkinsContainer.innerHTML = '<div class="loading">No check-ins or leaves today</div>';
        return;
    }
    
    todayCheckins.forEach(record => {
        const item = document.createElement('div');
        item.className = 'checkin-item';
        
        const checkinTime = formatTimeIst(parseUtcDate(record.checkInTime));
        const checkinDate = formatDateIst(parseUtcDate(record.checkInTime));
        const checkoutTime = record.checkOutTime 
            ? formatTimeIst(parseUtcDate(record.checkOutTime))
            : null;
        const durationStr = calculateDuration(record.checkInTime, record.checkOutTime);
            
        const selfieInHtml = record.checkInSelfieUrl 
            ? `<img src="${resolveImageSrc(record.checkInSelfieUrl)}" onclick="viewImageModal('${resolveImageSrc(record.checkInSelfieUrl)}', 'Check-In Selfie', '${new Date(record.checkInTime).toLocaleString()}', '${(record.checkInAddress || '').replace(/'/g, "\\'")}', '${record.checkInLatitude}', '${record.checkInLongitude}')" alt="In" title="Check-In Selfie" style="width: 30px; height: 30px; border-radius: 50%; object-fit: cover; cursor: pointer; box-shadow: 0 2px 5px rgba(0,0,0,0.3);" />` 
            : `<div style="width: 30px; height: 30px; border-radius: 50%; background: rgba(255,255,255,0.1); display: flex; align-items: center; justify-content: center; font-size: 0.9rem; color: var(--text-secondary);">IN</div>`;
            
        const selfieOutHtml = record.checkOutSelfieUrl 
            ? `<img src="${resolveImageSrc(record.checkOutSelfieUrl)}" onclick="viewImageModal('${resolveImageSrc(record.checkOutSelfieUrl)}', 'Check-Out Selfie', '${record.checkOutTime ? new Date(record.checkOutTime).toLocaleString() : ''}', '${(record.checkOutAddress || '').replace(/'/g, "\\'")}', '${record.checkOutLatitude}', '${record.checkOutLongitude}')" alt="Out" title="Check-Out Selfie" style="width: 30px; height: 30px; border-radius: 50%; object-fit: cover; cursor: pointer; box-shadow: 0 2px 5px rgba(0,0,0,0.3);" />` 
            : (record.checkOutTime ? `<div style="width: 30px; height: 30px; border-radius: 50%; background: rgba(255,255,255,0.1); display: flex; align-items: center; justify-content: center; font-size: 0.9rem; color: var(--text-secondary);">OUT</div>` : '');
            
        const selfieHtml = `<div style="display: flex; gap: 5px; margin-right: 15px; flex-shrink: 0;">${selfieInHtml}${selfieOutHtml}</div>`;
            
        item.style.display = 'flex';
        item.style.alignItems = 'center';
            
        item.innerHTML = `
            ${selfieHtml}
            <div class="checkin-user" style="flex: 1;">
                <span class="checkin-name" style="display: flex; align-items: center; gap: 8px;">
                    ${record.employeeName}
                    ${record.dailyTotalTime && record.dailyTotalTime !== '00:00:00' ? `<span style="background: rgba(85,230,193,0.1); color: #55E6C1; padding: 2px 8px; border-radius: 12px; font-size: 0.75rem; font-weight: bold;">Daily Total: ${record.dailyTotalTime}</span>` : ''}
                </span>
                <span class="checkin-time">In: ${checkinTime} ${checkoutTime ? `| Out: ${checkoutTime}` : ''} | Spent: ${durationStr}${checkoutTime ? '' : ' (Active)'}</span>
                <span style="font-size: 0.8rem; color: var(--text-secondary); display: block; margin-top: 4px;">${record.checkInAddress || ''} ${createMapsLink(record.checkInAddress)}</span>
            </div>
            <span class="checkin-status ${checkoutTime ? 'status-out' : 'status-in'}">
                ${checkoutTime ? 'Checked Out' : 'Active'}
            </span>
        `;
        checkinsContainer.appendChild(item);
    });
    
    leavesToday.forEach(leave => {
        const item = document.createElement('div');
        item.className = 'checkin-item';
        item.style.borderLeft = '3px solid var(--orange)';
        item.style.background = 'rgba(249, 115, 22, 0.05)';
        
        const start = formatDateIst(parseUtcDate(leave.startDate));
        const end = formatDateIst(parseUtcDate(leave.endDate));
        
        item.innerHTML = `
            <div class="checkin-user">
                <span class="checkin-name" style="color: var(--orange); font-weight: 600;">🌴 ${leave.employeeName}</span>
                <span class="checkin-time">On Leave: ${leave.leaveType} | ${start} to ${end}</span>
            </div>
            <span class="checkin-status" style="background: rgba(249, 115, 22, 0.2); color: var(--orange); border: 1px solid rgba(249, 115, 22, 0.3);">
                On Leave
            </span>
        `;
        checkinsContainer.appendChild(item);
    });
}

// Connect to SignalR Location Hub
function connectSignalR() {
    if (hubConnection) {
        hubConnection.stop();
    }
    
    hubConnection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/location", {
            accessTokenFactory: () => authToken
        })
        .withAutomaticReconnect()
        .build();
        
    hubConnection.on("ReceiveLocationUpdate", (telemetry) => {
        console.log("Live Telemetry Update:", telemetry);
        updateMapMarker(telemetry);
    });
    
    hubConnection.start()
        .then(() => {
            console.log("Connected to LocationHub WebSocket");
        })
        .catch(err => {
            console.error("SignalR Connection Error:", err);
        });
}

// Update Map Marker for an Employee
function updateMapMarker(telemetry) {
    const { employeeId, employeeName, latitude, longitude, speed, batteryLevel } = telemetry;
    const latlng = [latitude, longitude];
    
    if (markers[employeeId]) {
        markers[employeeId].setLatLng(latlng);
    } else {
        const customIcon = L.divIcon({
            className: 'live-marker-icon',
            html: `<div class="marker-pulse"></div><div class="marker-dot"></div>`,
            iconSize: [20, 20],
            iconAnchor: [10, 10]
        });
        
        markers[employeeId] = L.marker(latlng, { icon: customIcon }).addTo(map);
    }
    
    const speedText = speed ? `${(speed * 3.6).toFixed(1)} km/h` : 'Stationary';
    const batteryText = batteryLevel ? `🔋 ${Math.round(batteryLevel * 100)}%` : '';
    
    markers[employeeId].bindPopup(`
        <div style="font-family: var(--font-sans); color: #000; padding: 4px;">
            <strong style="font-size: 0.95rem;">${employeeName}</strong><br/>
            <span style="font-size: 0.8rem; color: #555;">Speed: ${speedText}</span><br/>
            <span style="font-size: 0.75rem; color: #777;">${batteryText}</span>
        </div>
    `);
}

// ==========================================
// EMPLOYEE DASHBOARD FUNCTIONS
// ==========================================

async function refreshEmployeeData() {
    try {
        // Fetch personal details from tblUsersRegistration (via API)
        const profileRes = await fetch('/api/employee/me', {
            headers: { 'Authorization': `Bearer ${authToken}` }
        });
        if (profileRes.ok) {
            const profile = await profileRes.json();
            const avatarElem = document.getElementById('my-profile-avatar');
            const _profileUrl = getProfileImageUrl(profile);
            if (_profileUrl) {
                avatarElem.innerHTML = `<img src="${_profileUrl}" style="width: 100%; height: 100%; object-fit: cover; border-radius: 50%;" onerror="this.parentElement.textContent='${(profile.firstName ? profile.firstName.charAt(0) : 'U') + (profile.lastName ? profile.lastName.charAt(0) : '')}'.toUpperCase()">`;
            } else {
                const initF = profile.firstName ? profile.firstName.charAt(0) : 'U';
                const initL = profile.lastName ? profile.lastName.charAt(0) : '';
                avatarElem.textContent = (initF + initL).toUpperCase();
            }
            document.getElementById('my-profile-name').textContent = `${profile.firstName || 'Employee'} ${profile.lastName || ''}`;
            document.getElementById('my-profile-email').textContent = `✉️ ${profile.email || profile.Email || 'No Email'}`;
            document.getElementById('my-profile-dept').textContent = `🏢 ${profile.departmentName || profile.DepartmentName || 'General'}`;
            document.getElementById('my-profile-role-badge').textContent = profile.role || profile.Designation || 'Employee';

            // Populate balances
            if (profile.TotalLeaves !== undefined) {
                document.getElementById('bal-total').textContent = profile.TotalLeaves;
                document.getElementById('bal-used').textContent = profile.UsedLeaves;
                document.getElementById('bal-rem').textContent = profile.RemainingLeaves;
                document.getElementById('bal-pend').textContent = profile.PendingRequests || 0;
            }

            const detailsGrid = document.getElementById('extended-profile-details');
            if (detailsGrid) {
                detailsGrid.innerHTML = '';
                const skipKeys = ['Id', 'UsersRegistrationId', 'Password', 'PasswordHash', 'ProfilePictureUrl', 'ProfileImagePath', 'AadhaarPath', 'AdditionalCertificatePath', 'GraduationMarksheetPath', 'PanPath', 'ResumePath', 'TenthMarksheetPath', 'TwelfthMarksheetPath', 'GeofenceLatitude', 'GeofenceLongitude', 'GeofenceRadiusInMeters'];
                
                for (const [key, val] of Object.entries(profile)) {
                    if (skipKeys.includes(key) || val === null || val === '') continue;
                    
                    // Format key like "EmployeeCode" -> "Employee Code"
                    const formattedKey = key.replace(/([A-Z])/g, ' $1').trim();
                    
                    const item = document.createElement('div');
                    item.style.padding = '12px';
                    item.style.background = 'rgba(255, 255, 255, 0.05)';
                    item.style.borderRadius = '8px';
                    item.innerHTML = `
                        <div style="font-size: 0.8rem; color: var(--text-secondary); text-transform: uppercase; letter-spacing: 0.5px; margin-bottom: 4px;">${formattedKey}</div>
                        <div style="font-weight: 500; color: var(--text-primary); word-break: break-word;">${val}</div>
                    `;
                    detailsGrid.appendChild(item);
                }
                if (detailsGrid.innerHTML === '') {
                    detailsGrid.innerHTML = '<div style="color: var(--text-secondary);">No additional details available.</div>';
                }
            }
        }

        // Find geolocation coordinates
        const coords = await getCoordinates();
        terminalLocation.innerHTML = `<span class="loc-icon">📍</span> GPS: ${coords.lat.toFixed(4)}, ${coords.lng.toFixed(4)}`;
        
        // Fetch Active Attendance Record
        const activeRes = await fetch('/api/attendance/active', {
            headers: { 'Authorization': `Bearer ${authToken}` }
        });
        
        if (activeRes.ok) {
            const activeRecord = await activeRes.json();
            setTerminalCheckedIn(activeRecord.checkInTime);
        } else {
            setTerminalCheckedOut();
        }
        
        // Fetch Leaves History
        await refreshEmployeeLeaves();
        
        // Fetch Attendance History
        await refreshEmployeeHistory();
        
    } catch (err) {
        console.error('Error refreshing employee dashboard:', err);
    }
}

function setTerminalCheckedIn(checkInTimeStr) {
    userStatusDot.classList.add('active');
    userStatusText.textContent = "ON DUTY";
    userStatusText.style.color = "var(--green)";
    
    checkinBtn.classList.add('hidden');
    checkoutBtn.classList.remove('hidden');
    
    startWorkTimer(checkInTimeStr);
}

function setTerminalCheckedOut() {
    userStatusDot.classList.remove('active');
    userStatusText.textContent = "OFF DUTY";
    userStatusText.style.color = "var(--text-secondary)";
    
    checkoutBtn.classList.add('hidden');
    checkinBtn.classList.remove('hidden');
    
    stopWorkTimer();
}

function startWorkTimer(checkInTimeStr) {
    if (workTimerInterval) clearInterval(workTimerInterval);
    
    const checkInTime = parseUtcDate(checkInTimeStr);
    
    function updateTimer() {
        const diffMs = new Date() - checkInTime;
        if (diffMs < 0) {
            document.getElementById('work-timer').textContent = "00:00:00";
            return;
        }
        const diffHrs = Math.floor(diffMs / 3600000);
        const diffMins = Math.floor((diffMs % 3600000) / 60000);
        const diffSecs = Math.floor((diffMs % 60000) / 1000);
        
        const pad = (num) => String(num).padStart(2, '0');
        document.getElementById('work-timer').textContent = `${pad(diffHrs)}:${pad(diffMins)}:${pad(diffSecs)}`;
    }
    
    updateTimer();
    workTimerInterval = setInterval(updateTimer, 1000);
}

function stopWorkTimer() {
    if (workTimerInterval) {
        clearInterval(workTimerInterval);
        workTimerInterval = null;
    }
    document.getElementById('work-timer').textContent = "00:00:00";
}

// Check-In button click
checkinBtn.addEventListener('click', async () => {
    checkinBtn.disabled = true;
    terminalLocation.innerHTML = `<span class="loc-icon">📍</span> Processing Check-in...`;
    
    try {
        const coords = await getCoordinates();
        const response = await fetchWithAuth('/api/attendance/check-in', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                latitude: coords.lat,
                longitude: coords.lng,
                address: `Lat: ${coords.lat.toFixed(5)}, Lon: ${coords.lng.toFixed(5)}`,
                selfieBase64: "",
                deviceInfo: "Web Browser Console"
            })
        });
        
        if (response.ok) {
            const data = await response.json();
            setTerminalCheckedIn(data.checkInTime);
            await refreshEmployeeHistory();
        } else {
            const err = await response.json();
            alert(err.message || 'Check-in failed.');
        }
    } catch (err) {
        console.error(err);
    } finally {
        checkinBtn.disabled = false;
        refreshEmployeeData();
    }
});

// Check-Out button click
checkoutBtn.addEventListener('click', async () => {
    checkoutBtn.disabled = true;
    terminalLocation.innerHTML = `<span class="loc-icon">📍</span> Processing Check-out...`;
    
    try {
        const coords = await getCoordinates();
        const response = await fetchWithAuth('/api/attendance/check-out', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                latitude: coords.lat,
                longitude: coords.lng,
                address: `Lat: ${coords.lat.toFixed(5)}, Lon: ${coords.lng.toFixed(5)}`,
                selfieBase64: ""
            })
        });
        
        if (response.ok) {
            setTerminalCheckedOut();
            await refreshEmployeeHistory();
        } else {
            const err = await response.json();
            alert(err.message || 'Check-out failed.');
        }
    } catch (err) {
        console.error(err);
    } finally {
        checkoutBtn.disabled = false;
        refreshEmployeeData();
    }
});

// Refresh personal leaves list
async function refreshEmployeeLeaves() {
    try {
        const response = await fetchWithAuth('/api/leave/my-leaves');
        const leaves = await response.json();
        
        myLeavesContainer.innerHTML = '';
        if (leaves.length === 0) {
            myLeavesContainer.innerHTML = '<div class="loading">No leave applications found</div>';
            return;
        }
        
        leaves.forEach(leave => {
            const startDate = formatDateIst(new Date(leave.startDate));
            const endDate = formatDateIst(new Date(leave.endDate));
            const card = document.createElement('div');
            card.className = 'leave-card';
            
            const statusText = leave.status || 'Pending';
            const badgeClass = `status-badge-${statusText.toLowerCase()}`;
            
            card.innerHTML = `
                <div class="leave-info" style="display: flex; justify-content: space-between; align-items: center;">
                    <div>
                        <span class="leave-emp">${leave.leaveType}</span>
                        <span class="badge-status ${badgeClass}">${leave.status}</span>
                    </div>
                    ${leave.status === 'PendingManager' ? `<button onclick="window.cancelMyLeave('${leave.id}')" style="background: rgba(255, 82, 82, 0.2); color: #ff5252; border: 1px solid rgba(255, 82, 82, 0.5); padding: 4px 8px; border-radius: 4px; cursor: pointer; font-size: 0.75rem; transition: background 0.2s;">Cancel</button>` : ''}
                </div>
                <div class="leave-dates">${startDate} - ${endDate}</div>
                <div class="leave-reason" style="margin-bottom: 0;">"${leave.reason}"</div>
                ${leave.attachmentPath ? `<div style="margin-top: 8px; font-size: 0.8rem;"><a href="${leave.attachmentPath}" target="_blank" style="color: var(--accent); text-decoration: underline; display: inline-flex; align-items: center; gap: 4px;">📎 View Attachment</a></div>` : ''}
                ${leave.rejectionReason 
                    ? `<div style="font-size: 0.75rem; color: ${leave.status === 'Approved' ? 'var(--green)' : 'var(--red)'}; margin-top: 6px;">
                        ${leave.status === 'Approved' ? 'Admin Remark:' : 'Rejected:'} ${leave.rejectionReason}
                       </div>` 
                    : ''}
            `;
            myLeavesContainer.appendChild(card);
        });
    } catch (err) {
        console.error(err);
    }
}

// Cancel personal leave
window.cancelMyLeave = async (leaveId) => {
    if (!confirm('Are you sure you want to cancel this leave request?')) return;
    try {
        const response = await fetchWithAuth(`/api/leave/${leaveId}`, { method: 'DELETE' });
        if (!response.ok) {
            const data = await response.json();
            alert(data.message || 'Failed to cancel leave.');
            return;
        }
        
        // Show notification and refresh
        showNotification('Leave cancelled successfully.', 'success');
        refreshEmployeeLeaves();
    } catch (e) {
        console.error(e);
        alert('An error occurred. Please try again.');
    }
};

// Refresh personal attendance history
async function refreshEmployeeHistory(loadAll = false) {
    try {
        const url = loadAll ? `/api/attendance/history?startDate=2000-01-01` : `/api/attendance/history`;
        const response = await fetchWithAuth(url);
        const records = await response.json();
        
        myAttendanceContainer.innerHTML = '';
        if (records.length === 0) {
            myAttendanceContainer.innerHTML = '<div class="loading">No history found</div>';
            return;
        }
        
        records.forEach(record => {
            const checkinTime = formatTimeIst(parseUtcDate(record.checkInTime));
            const checkinDate = formatDateIst(parseUtcDate(record.checkInTime));
            const checkoutTime = record.checkOutTime 
                ? formatTimeIst(parseUtcDate(record.checkOutTime))
                : 'Active';
            const durationStr = calculateDuration(record.checkInTime, record.checkOutTime);
                
            const item = document.createElement('div');
            item.className = 'checkin-item';
            item.innerHTML = `
                <div class="checkin-user">
                    <span class="checkin-name" style="display: flex; align-items: center; gap: 8px;">
                        ${checkinDate} 
                        ${record.dailyTotalTime && record.dailyTotalTime !== '00:00:00' ? `<span style="background: rgba(85,230,193,0.1); color: #55E6C1; padding: 2px 8px; border-radius: 12px; font-size: 0.75rem; font-weight: bold;">Daily Total: ${record.dailyTotalTime}</span>` : ''}
                    </span>
                    <span class="checkin-time">In: ${checkinTime} ${record.checkOutTime ? `| Out: ${checkoutTime}` : ''} | Spent: ${durationStr}${record.checkOutTime ? '' : ' (Active)'}</span>
                    <span style="font-size: 0.8rem; color: var(--text-secondary); display: block; margin-top: 4px;">${record.checkInAddress || ''} ${createMapsLink(record.checkInAddress)}</span>
                </div>
                <span class="checkin-status ${record.checkOutTime ? 'status-out' : 'status-in'}">
                    ${record.checkOutTime ? 'Checked Out' : 'Active'}
                </span>
            `;
            myAttendanceContainer.appendChild(item);
        });

        if (!loadAll && records.length > 0) {
            const btnContainer = document.createElement('div');
            btnContainer.style.cssText = 'display: flex; justify-content: center; margin-top: 15px;';
            btnContainer.innerHTML = `<button class="btn secondary-btn" style="width: auto; padding: 8px 16px; font-size: 0.85rem;">Load All Logs</button>`;
            btnContainer.querySelector('button').onclick = () => refreshEmployeeHistory(true);
            myAttendanceContainer.appendChild(btnContainer);
        }
    } catch (err) {
        console.error(err);
    }
}

// Apply Leave Request Form submit
leaveForm.addEventListener('submit', async (e) => {
    e.preventDefault();
    leaveSuccessMsg.classList.add('hidden');
    leaveErrorMsg.classList.add('hidden');
    
    const leaveType = document.getElementById('leave-type').value;
    const startDate = document.getElementById('leave-start').value;
    const endDate = document.getElementById('leave-end').value;
    const reason = document.getElementById('leave-reason').value;
    
    let attachmentPath = null;
    const attachmentInput = document.getElementById('leave-attachment');
    if (attachmentInput && attachmentInput.files && attachmentInput.files.length > 0) {
        const file = attachmentInput.files[0];
        const formData = new FormData();
        formData.append('file', file);
        try {
            const uploadRes = await fetch('/api/upload/document', {
                method: 'POST',
                body: formData
            });
            if (!uploadRes.ok) throw new Error('File upload failed.');
            const uploadData = await uploadRes.json();
            attachmentPath = uploadData.path;
        } catch (err) {
            leaveErrorMsg.textContent = 'Failed to upload attachment: ' + err.message;
            leaveErrorMsg.classList.remove('hidden');
            return;
        }
    }
    
    try {
        const response = await fetchWithAuth('/api/leave/apply', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                leaveType,
                startDate,
                endDate,
                reason,
                attachmentPath
            })
        });
        
        if (response.ok) {
            leaveSuccessMsg.classList.remove('hidden');
            leaveForm.reset();
            await refreshEmployeeLeaves();
        } else {
            const err = await response.json();
            throw new Error(err.message || 'Failed to submit leave application.');
        }
    } catch (err) {
        leaveErrorMsg.textContent = err.message;
        leaveErrorMsg.classList.remove('hidden');
    }
});

// Inject CSS styles for live marker pulse animations
const styleEl = document.createElement('style');
styleEl.innerHTML = `
    .live-marker-icon {
        position: relative;
    }
    .marker-dot {
        width: 10px;
        height: 10px;
        background-color: #8b5cf6;
        border: 2px solid #fff;
        border-radius: 50%;
        position: absolute;
        top: 5px;
        left: 5px;
        box-shadow: 0 0 10px rgba(139, 92, 246, 0.8);
    }
    .marker-pulse {
        width: 20px;
        height: 20px;
        border-radius: 50%;
        background-color: rgba(139, 92, 246, 0.4);
        position: absolute;
        top: 0;
        left: 0;
        animation: marker-glow 1.5s infinite ease-out;
    }
    @keyframes marker-glow {
        0% { transform: scale(0.3); opacity: 1; }
        100% { transform: scale(1.8); opacity: 0; }
    }
`;
document.head.appendChild(styleEl);

// ==========================================
// RFID SCANNER INTEGRATION
// ==========================================
let rfidBuffer = '';
let lastKeyTime = Date.now();
const RFID_TIMEOUT_MS = 50; // Max time between keystrokes from a scanner
const rfidModal = document.getElementById('rfid-scan-modal');
const rfidDetails = document.getElementById('rfid-employee-details');
const rfidCloseBtn = document.getElementById('close-rfid-modal-btn');

if (rfidCloseBtn) {
    rfidCloseBtn.addEventListener('click', () => {
        rfidModal.classList.add('hidden');
    });
}

document.addEventListener('keydown', async (e) => {
    // Ignore input if user is typing in an input field
    if (e.target.tagName === 'INPUT' || e.target.tagName === 'TEXTAREA') return;

    const currentTime = Date.now();
    
    // If it's been too long since the last key, reset the buffer
    if (currentTime - lastKeyTime > RFID_TIMEOUT_MS) {
        rfidBuffer = '';
    }
    lastKeyTime = currentTime;

    // A scanner usually terminates with the Enter key
    if (e.key === 'Enter') {
        if (rfidBuffer.length > 3) {
            processRfidTag(rfidBuffer);
        }
        rfidBuffer = '';
        return;
    }

    // Only accept alphanumeric characters
    if (e.key.length === 1 && /[a-zA-Z0-9]/.test(e.key)) {
        rfidBuffer += e.key;
    }
});

function processRfidTag(tag) {
    console.log("Processing RFID:", tag);
    handleRfidScan(tag);
}

async function handleRfidScan(rfidTag) {
    console.log("Scanned RFID:", rfidTag);
    rfidModal.classList.remove('hidden');
    rfidDetails.innerHTML = '<div class="loading">Fetching employee data...</div>';

    try {
        const response = await fetch(`/api/employee/rfid/${rfidTag}`);
        if (!response.ok) {
            throw new Error('RFID tag not recognized or employee not found.');
        }

        const employee = await response.json();
        
        rfidDetails.innerHTML = `
            <div style="font-size: 4rem; margin-bottom: 10px;">👤</div>
            <h2 style="margin: 5px 0;">${employee.firstName} ${employee.lastName}</h2>
            <p style="color: var(--text-secondary); margin: 0;">${employee.departmentName} - ${employee.role}</p>
            <p style="color: var(--green); margin-top: 15px; font-weight: bold;">Access Granted</p>
        `;
    } catch (err) {
        rfidDetails.innerHTML = `
            <div style="font-size: 3rem; color: var(--red); margin-bottom: 10px;">⚠️</div>
            <h3 style="color: var(--red); margin: 5px 0;">Access Denied</h3>
            <p>${err.message}</p>
        `;
    }
}

// Connect to a USB Serial RFID scanner using Web Serial API
async function connectSerialScanner() {
    if (!('serial' in navigator)) {
        alert('Web Serial API not supported in this browser.');
        return;
    }
    try {
        const port = await navigator.serial.requestPort();
        await port.open({ baudRate: 9600 }); // Adjust based on scanner settings
        const textDecoder = new TextDecoderStream();
        const readableStreamClosed = port.readable.pipeTo(textDecoder.writable);
        const reader = textDecoder.readable.getReader();
        let buffer = '';
        while (true) {
            const { value, done } = await reader.read();
            if (done) break; // Reader closed
            buffer += value;
            // Assume scanner sends a newline after each tag
            const lines = buffer.split('\n');
            while (lines.length > 1) {
                const tag = lines.shift().trim();
                if (tag) {
                    processRfidTag(tag);
                }
            }
            buffer = lines[0];
        }
    } catch (err) {
        console.error('Serial connection error:', err);
        alert('Failed to connect to serial scanner: ' + err.message);
    }
}

// Connect to a Bluetooth Low Energy RFID scanner using Web Bluetooth API
async function connectBluetoothScanner() {
    if (!('bluetooth' in navigator)) {
        alert('Web Bluetooth API not supported in this browser.');
        return;
    }
    try {
        const device = await navigator.bluetooth.requestDevice({
            // Adjust filters to match your scanner's advertised services
            acceptAllDevices: true,
            optionalServices: ['battery_service']
        });
        const server = await device.gatt.connect();
        // Replace the service/characteristic UUIDs with those provided by the scanner vendor
        const service = await server.getPrimaryService('battery_service');
        const characteristic = await service.getCharacteristic('battery_level');
        await characteristic.startNotifications();
        characteristic.addEventListener('characteristicvaluechanged', event => {
            const value = new TextDecoder().decode(event.target.value);
            const tag = value.trim();
            if (tag) {
                processRfidTag(tag);
            }
        });
    } catch (err) {
        console.error('Bluetooth connection error:', err);
        alert('Failed to connect to Bluetooth scanner: ' + err.message);
    }
}

// Attach listeners to UI buttons (if they exist)
const serialBtn = document.getElementById('connect-serial-btn');
if (serialBtn) {
    serialBtn.addEventListener('click', connectSerialScanner);
}
const bluetoothBtn = document.getElementById('connect-bluetooth-btn');
if (bluetoothBtn) {
    bluetoothBtn.addEventListener('click', connectBluetoothScanner);
}


// ========== MANAGER DASHBOARD LOGIC ==========

async function refreshManagerData() {
    await fetchCurrentMonthApprovedLeaves();
    await Promise.all([
        loadManagerTeam(),
        loadManagerPendingLeaves()
    ]);
}

async function loadManagerTeam() {
    const container = document.getElementById('manager-team-list-container');
    container.innerHTML = '<div class="loading">Loading team...</div>';
    
    try {
        const response = await fetchWithAuth('/api/employee/team');
        if (!response.ok) throw new Error('Failed to load team data.');
        
        managerTeam = await response.json();
        renderManagerTeam();
        
    } catch (err) {
        container.innerHTML = `<div style="padding: 20px; color: var(--danger);">${err.message}</div>`;
    }
}

function renderManagerTeam() {
    const container = document.getElementById('manager-team-list-container');
    const searchInput = document.getElementById('manager-team-search');
    const filterText = searchInput ? searchInput.value.toLowerCase() : '';
    
    container.innerHTML = '';
    
    const filteredTeam = managerTeam.filter(emp => {
        const name = `${emp.firstName || ''} ${emp.lastName || ''}`.toLowerCase();
        const email = (emp.email || '').toLowerCase();
        const dept = (emp.departmentName || '').toLowerCase();
        return name.includes(filterText) || email.includes(filterText) || dept.includes(filterText);
    });
    
    if (filteredTeam.length === 0) {
        container.innerHTML = '<div style="padding: 20px; color: var(--text-secondary); text-align: center;">No team members found.</div>';
        return;
    }
    
    filteredTeam.forEach(emp => {
        const onLeave = isEmployeeOnLeaveToday(emp.id);
        const card = document.createElement('div');
        card.className = 'emp-list-item';
        card.style.cssText = 'padding: 15px; border-bottom: 1px solid var(--border-color); cursor: pointer; transition: background 0.2s;';
        card.innerHTML = `
            <div style="font-weight: 600; font-size: 1.1rem; color: var(--text-primary);">${emp.firstName} ${emp.lastName || ''} ${onLeave ? '<span style="color: var(--orange); font-size: 0.8rem; margin-left: 5px; font-weight: 500;">🌴 On Leave Today</span>' : ''}</div>
            <div style="font-size: 0.85rem; color: var(--text-secondary); margin-top: 4px;">✉️ ${emp.email || 'No email'} | 🏢 ${emp.departmentName || 'General'}</div>
        `;
        
        card.addEventListener('mouseenter', () => { card.style.background = 'rgba(255,255,255,0.05)'; });
        card.addEventListener('mouseleave', () => { card.style.background = 'transparent'; });
        
        card.addEventListener('click', () => {
            // Highlight selected card
            document.querySelectorAll('#manager-team-list-container .emp-list-item').forEach(c => c.style.borderLeft = 'none');
            card.style.borderLeft = '4px solid var(--primary)';
            
            loadManagerEmployeeDetails(emp);
        });
        
        container.appendChild(card);
    });
}

async function loadManagerEmployeeDetails(emp, loadAll = false) {
    document.getElementById('manager-employee-details-placeholder').style.display = 'none';
    document.getElementById('manager-employee-details').style.display = 'flex';
    document.getElementById('manager-selected-emp-name').textContent = `${emp.firstName} ${emp.lastName || ''} - Logs`;
    
    // Fetch Attendance
    const attContainer = document.getElementById('manager-emp-attendance-container');
    attContainer.innerHTML = '<div class="loading">Loading attendance...</div>';
    try {
        const url = loadAll ? `/api/attendance/employee/${emp.id}/history?startDate=2000-01-01` : `/api/attendance/employee/${emp.id}/history`;
        const attResponse = await fetchWithAuth(url);
        if (!attResponse.ok) throw new Error('Failed to load attendance.');
        const attData = await attResponse.json();
        
        if (!attData || attData.length === 0) {
            attContainer.innerHTML = '<div style="padding: 10px; color: var(--text-secondary);">No attendance records found.</div>';
        } else {
            attContainer.innerHTML = '';
            attData.forEach(record => {
                const checkInDate = parseUtcDate(record.checkInTime);
                const checkOutDate = record.checkOutTime ? parseUtcDate(record.checkOutTime) : null;
                const checkInStr = checkInDate ? checkInDate.toLocaleDateString() : '';
                const checkInTimeStr = checkInDate ? checkInDate.toLocaleTimeString([], {hour: '2-digit', minute:'2-digit'}) : '';
                const checkOutTimeStr = checkOutDate ? checkOutDate.toLocaleTimeString([], {hour: '2-digit', minute:'2-digit'}) : 'Pending';
                const durationStr = calculateDuration(record.checkInTime, record.checkOutTime);
                
                const item = document.createElement('div');
                item.className = 'checkin-item';
                item.style.cssText = 'padding: 10px; border-bottom: 1px solid var(--border-color); font-size: 0.85rem; display: flex; justify-content: space-between; align-items: center;';
                item.innerHTML = `
                    <span>📅 ${checkInStr}</span>
                    <span>🟢 In: ${checkInTimeStr}</span>
                    <span>🔴 Out: ${checkOutTimeStr}</span>
                    <span style="font-weight: 600; color: var(--accent);">⏱️ Spent: ${durationStr}${record.checkOutTime ? '' : ' (Active)'}</span>
                `;
                attContainer.appendChild(item);
            });

            if (!loadAll && attData.length > 0) {
                const btnContainer = document.createElement('div');
                btnContainer.style.cssText = 'display: flex; justify-content: center; margin-top: 15px;';
                btnContainer.innerHTML = `<button class="btn secondary-btn" style="width: auto; padding: 6px 12px; font-size: 0.8rem;">Load All Logs</button>`;
                btnContainer.querySelector('button').onclick = () => loadManagerEmployeeDetails(emp, true);
                attContainer.appendChild(btnContainer);
            }
        }
    } catch(err) {
        attContainer.innerHTML = `<div style="padding: 10px; color: var(--danger);">${err.message}</div>`;
    }
    
    // Fetch Leaves
    const leaveContainer = document.getElementById('manager-emp-leaves-container');
    leaveContainer.innerHTML = '<div class="loading">Loading leaves...</div>';
    try {
        const leaveResponse = await fetchWithAuth(`/api/leave/employee/${emp.id}/history`);
        if (!leaveResponse.ok) throw new Error('Failed to load leaves.');
        const leaveData = await leaveResponse.json();
        
        if (!leaveData || leaveData.length === 0) {
            leaveContainer.innerHTML = '<div style="padding: 10px; color: var(--text-secondary);">No leave records found.</div>';
        } else {
            leaveContainer.innerHTML = '';
            leaveData.forEach(record => {
                const item = document.createElement('div');
                item.className = 'leave-item';
                item.style.cssText = 'padding: 10px; border-bottom: 1px solid var(--border-color); font-size: 0.85rem;';
                item.innerHTML = `
                    <div style="display: flex; justify-content: space-between; margin-bottom: 4px;">
                        <strong>${record.leaveType}</strong>
                        <span style="color: var(--primary);">${record.status}</span>
                    </div>
                    <div style="color: var(--text-secondary);">
                        ${new Date(record.startDate).toLocaleDateString()} - ${new Date(record.endDate).toLocaleDateString()}
                    </div>
                `;
                leaveContainer.appendChild(item);
            });
        }
    } catch(err) {
        leaveContainer.innerHTML = `<div style="padding: 10px; color: var(--danger);">${err.message}</div>`;
    }
}

document.getElementById('manager-close-details-btn').addEventListener('click', () => {
    document.getElementById('manager-employee-details').style.display = 'none';
    document.getElementById('manager-employee-details-placeholder').style.display = 'flex';
    document.querySelectorAll('#manager-team-list-container .emp-list-item').forEach(c => c.style.borderLeft = 'none');
});

async function loadManagerPendingLeaves() {
    const container = document.getElementById('manager-leaves-container');
    container.innerHTML = '<div class="loading">Loading requests...</div>';
    
    try {
        const response = await fetchWithAuth('/api/leave/pending');
        if (!response.ok) throw new Error('Failed to load requests.');
        
        const data = await response.json();
        
        if (!data || data.length === 0) {
            container.innerHTML = '<div style="padding: 20px; color: var(--text-secondary); text-align: center;">No pending requests.</div>';
            return;
        }
        
        container.innerHTML = '';
        data.forEach(req => {
            const item = document.createElement('div');
            item.className = 'leave-item glass-card';
            item.style.cssText = 'padding: 15px; margin-bottom: 15px; border-left: 4px solid var(--accent);';
            item.innerHTML = `
                <div style="display: flex; justify-content: space-between; align-items: flex-start; margin-bottom: 10px;">
                    <div>
                        <strong style="color: var(--text-primary); font-size: 1.1rem;">${req.employeeName}</strong>
                        <div style="color: var(--text-secondary); font-size: 0.85rem; margin-top: 4px;">${req.leaveType}</div>
                    </div>
                    <span style="background: var(--primary-glow); color: var(--primary); padding: 4px 8px; border-radius: 4px; font-size: 0.75rem; font-weight: 600;">
                        ${new Date(req.startDate).toLocaleDateString()} - ${new Date(req.endDate).toLocaleDateString()}
                    </span>
                </div>
                <div style="color: var(--text-secondary); font-size: 0.9rem; margin-bottom: 12px; background: rgba(0,0,0,0.2); padding: 8px; border-radius: 4px;">
                    📝 ${req.reason || 'No reason provided'}
                </div>
                ${req.attachmentPath ? `<div style="margin-bottom: 12px; font-size: 0.85rem;"><a href="${req.attachmentPath}" target="_blank" style="color: var(--primary); text-decoration: underline; display: inline-flex; align-items: center; gap: 4px;">📎 View Attachment</a></div>` : ''}
                <div style="display: flex; gap: 10px;">
                    <button class="btn primary-btn" style="padding: 6px 12px; font-size: 0.85rem;" onclick="actionLeave('${req.id}', true)">Approve</button>
                    <button class="btn danger-btn" style="padding: 6px 12px; font-size: 0.85rem; background: var(--danger);" onclick="actionLeave('${req.id}', false)">Reject</button>
                </div>
            `;
            container.appendChild(item);
        });
        
    } catch (err) {
        container.innerHTML = `<div style="padding: 20px; color: var(--danger);">${err.message}</div>`;
    }
}

// ========== UNIVERSAL LEAVE MODAL LOGIC ==========
const universalLeaveModal = document.getElementById('universal-leave-modal');
const closeUnivLeaveModalBtn = document.getElementById('close-univ-leave-modal-btn');

window.openApplyLeaveModal = async () => {
    universalLeaveModal.classList.remove('hidden');
    
    // Fetch my balances
    try {
        const response = await fetchWithAuth('/api/employee/me');
        if (response.ok) {
            const data = await response.json();
            document.getElementById('bal-total').textContent = data.TotalLeaves || 0;
            document.getElementById('bal-used').textContent = data.UsedLeaves || 0;
            document.getElementById('bal-rem').textContent = data.RemainingLeaves || 0;
            document.getElementById('bal-pend').textContent = data.PendingRequests || 0;
        }
    } catch (e) {
        console.error("Failed to load balances", e);
    }
};

closeUnivLeaveModalBtn.addEventListener('click', () => {
    universalLeaveModal.classList.add('hidden');
});

async function loadLeaveTypes() {
    try {
        const res = await fetchWithAuth('/api/leave/types');
        if (res.ok) {
            const types = await res.json();
            
            // Populate apply leave dropdown
            const leaveTypeSelect = document.getElementById('leave-type');
            if (leaveTypeSelect) {
                leaveTypeSelect.innerHTML = types.map(t => `<option value="${t.id}">${t.leaveName}</option>`).join('');
            }
            
            // Populate All Leaves filter dropdown
            const auditFilterSelect = document.getElementById('leave-audit-type-filter');
            if (auditFilterSelect) {
                auditFilterSelect.innerHTML = '<option value="">All Leave Types</option>' + 
                    types.map(t => `<option value="${t.leaveName}">${t.leaveName}</option>`).join('');
            }
        }
    } catch (e) {
        console.error("Failed to load leave types", e);
    }
}

async function loadHolidays() {
    try {
        const response = await fetchWithAuth('/api/holiday');
        if (!response.ok) return;
        const holidays = await response.json();
        
        const adminContainer = document.getElementById('admin-holidays-container');
        const empContainer = document.getElementById('emp-holidays-container');
        
        if (!holidays || holidays.length === 0) {
            const emptyMsg = '<div style="padding: 15px; color: var(--text-secondary); text-align: center;">No upcoming holidays.</div>';
            if (adminContainer) adminContainer.innerHTML = emptyMsg;
            if (empContainer) empContainer.innerHTML = emptyMsg;
            return;
        }
        
        const html = holidays.map(h => `
            <div class="leave-card" style="margin-bottom: 10px; padding: 12px; border-left: 4px solid var(--accent);">
                <div style="font-weight: 600; font-size: 0.95rem; color: var(--text-primary); margin-bottom: 4px;">${h.title}</div>
                <div style="display: flex; justify-content: space-between; align-items: center;">
                    <span style="font-size: 0.85rem; color: var(--text-secondary);">${new Date(h.holidayDate).toLocaleDateString(undefined, { weekday: 'short', year: 'numeric', month: 'short', day: 'numeric' })}</span>
                    <span style="font-size: 0.8rem; background: rgba(255,255,255,0.1); padding: 2px 8px; border-radius: 10px;">${h.isRecurring ? '🔄 Recurring' : '📅 One-time'}</span>
                </div>
                ${h.description ? `<div style="font-size: 0.8rem; color: var(--text-secondary); margin-top: 6px;">${h.description}</div>` : ''}
            </div>
        `).join('');
        
        if (adminContainer) adminContainer.innerHTML = html;
        if (empContainer) empContainer.innerHTML = html;
        
    } catch (err) {
        console.error('Failed to load holidays:', err);
    }
}

function viewImageModal(url, title, timestamp = '', location = '', lat = '', lon = '') {
    // Generate a static map URL or embed. We'll use a simple OpenStreetMap embed for the left tile
        const mapHtml = (lat && lon && lat !== 'null' && lon !== 'null') 
        ? `<iframe width="120" height="100%" frameborder="0" scrolling="no" marginheight="0" marginwidth="0" src="https://www.openstreetmap.org/export/embed.html?bbox=${parseFloat(lon)-0.005},${parseFloat(lat)-0.005},${parseFloat(lon)+0.005},${parseFloat(lat)+0.005}&amp;layer=mapnik&amp;marker=${lat},${lon}" style="border: none; border-right: 2px solid #FF9800; object-fit: cover; pointer-events: none;"></iframe>`
        : `<div style="width: 120px; height: 100%; background: #333; display: flex; align-items: center; justify-content: center; border-right: 2px solid #FF9800; color: #777;">No Map</div>`;

    let addressParts = location.split(',').map(s => s.trim()).filter(s => s.length > 0);
    let mainArea = addressParts.slice(0, 3).join(', ');
    let fullAddress = location;

    const modalHtml = `
        <div id="imageViewerModal" style="position: fixed; top: 0; left: 0; right: 0; bottom: 0; background: rgba(0,0,0,0.85); z-index: 10000; display: flex; flex-direction: column; align-items: center; justify-content: center; backdrop-filter: blur(5px);">
            <div style="width: 100%; padding: 20px; display: flex; justify-content: space-between; align-items: center; position: absolute; top: 0; z-index: 10001;">
                <span style="color: white; font-size: 1.2rem; font-weight: bold; text-shadow: 0 2px 4px rgba(0,0,0,0.8);">${title}</span>
                <button onclick="document.getElementById('imageViewerModal').remove()" style="background: none; border: none; color: white; font-size: 3rem; cursor: pointer; line-height: 1; text-shadow: 0 2px 4px rgba(0,0,0,0.8);">&times;</button>
            </div>
            <div style="position: relative; display: inline-block; max-width: 95%; max-height: 85vh; margin-top: 40px;">
                <img src="${url}" style="max-width: 100%; max-height: 85vh; border-radius: 8px; box-shadow: 0 10px 40px rgba(0,0,0,0.6);" />
                ${(timestamp || location) ? `
                <div style="position: absolute; bottom: 0; left: 0; right: 0; background: linear-gradient(to right, rgba(0,0,0,0.9) 0%, rgba(80,50,0,0.8) 100%); display: flex; flex-direction: row; border-bottom-left-radius: 8px; border-bottom-right-radius: 8px; overflow: hidden; box-shadow: 0 -5px 15px rgba(0,0,0,0.3); border-top: 3px solid #FF9800;">
                    <div style="flex-shrink: 0; display: flex;">
                        ${mapHtml}
                    </div>
                    <div style="flex-grow: 1; padding: 12px 15px; color: white; font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; font-size: 0.85rem; line-height: 1.4; overflow: hidden;">
                        <div id="modalMainArea" style="font-size: 1.05rem; font-weight: 600; margin-bottom: 2px; text-shadow: 1px 1px 2px rgba(0,0,0,0.8);">${mainArea || 'Unknown Location'}</div>
                        <div id="modalFullAddress" style="opacity: 0.9; margin-bottom: 8px; font-size: 0.75rem; white-space: nowrap; overflow: hidden; text-overflow: ellipsis;" title="${fullAddress}">${fullAddress}</div>
                        <div style="display: flex; flex-direction: column; gap: 2px;">
                            ${lat && lon ? `<div><span style="opacity: 0.9; font-weight: 500;">Lat ${lat}&deg;</span></div>` : ''}
                            ${lat && lon ? `<div><span style="opacity: 0.9; font-weight: 500;">Long ${lon}&deg;</span></div>` : ''}
                            <div style="margin-top: 4px;"><span style="opacity: 0.9; font-weight: 500;">${timestamp}</span></div>
                        </div>
                    </div>
                </div>
                ` : ''}
            </div>
        </div>
    `;
    document.body.insertAdjacentHTML('beforeend', modalHtml);

    // Fetch real address if missing
    if (lat && lon && lat !== 'null' && lon !== 'null' && (!location || location.startsWith('Lat:'))) {
        document.getElementById('modalMainArea').innerText = "Loading Address...";
        fetch(`https://nominatim.openstreetmap.org/reverse?format=json&lat=${lat}&lon=${lon}`, {
            headers: { 'Accept-Language': 'en-US,en;q=0.9' }
        })
        .then(res => res.json())
        .then(data => {
            if (data && data.display_name) {
                const parts = data.display_name.split(',').map(s => s.trim());
                document.getElementById('modalMainArea').innerText = parts.slice(0, 3).join(', ');
                document.getElementById('modalFullAddress').innerText = data.display_name;
                document.getElementById('modalFullAddress').title = data.display_name;
            } else {
                document.getElementById('modalMainArea').innerText = "Address not found";
            }
        }).catch(err => {
            document.getElementById('modalMainArea').innerText = "Location Error";
        });
    }
}
