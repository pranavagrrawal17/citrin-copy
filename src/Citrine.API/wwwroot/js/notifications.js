
// ========== NOTIFICATION LOGIC ==========

window.toggleNotifRecipient = async () => {
    const isSpecific = document.querySelector('input[name="notifRecipient"]:checked').value === 'specific';
    const group = document.getElementById('notif-specific-user-group');
    const select = document.getElementById('notif-employee-select');
    
    if (isSpecific) {
        group.classList.remove('hidden');
        if (select.options.length === 0) {
            select.innerHTML = '<option value="">Loading...</option>';
            try {
                const res = await fetchWithAuth('/api/employee');
                if (res.ok) {
                    const data = await res.json();
                    select.innerHTML = '<option value="">-- Select Employee --</option>';
                    data.forEach(emp => {
                        const opt = document.createElement('option');
                        opt.value = emp.id;
                        opt.textContent = `${emp.firstName} ${emp.lastName} (${emp.designation || 'Staff'})`;
                        select.appendChild(opt);
                    });
                } else {
                    select.innerHTML = '<option value="">Error loading</option>';
                }
            } catch (err) {
                select.innerHTML = '<option value="">Error loading</option>';
            }
        }
    } else {
        group.classList.add('hidden');
    }
};

window.sendAdminNotification = async () => {
    const isSpecific = document.querySelector('input[name="notifRecipient"]:checked').value === 'specific';
    const employeeId = isSpecific ? document.getElementById('notif-employee-select').value : null;
    const title = document.getElementById('notif-title').value.trim();
    const message = document.getElementById('notif-message').value.trim();
    
    if (!title || !message) {
        alert("Title and message are required.");
        return;
    }
    
    if (isSpecific && !employeeId) {
        alert("Please select an employee.");
        return;
    }
    
    const payload = {
        title: title,
        message: message,
        employeeId: employeeId
    };
    
    try {
        const btn = document.getElementById('btn-send-notification');
        const oldText = btn.textContent;
        btn.textContent = 'Sending...';
        btn.disabled = true;
        
        const response = await fetchWithAuth('/api/notification/send', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(payload)
        });
        
        btn.textContent = oldText;
        btn.disabled = false;
        
        if (response.ok) {
            alert('Notification sent successfully!');
            document.getElementById('notif-title').value = '';
            document.getElementById('notif-message').value = '';
        } else {
            const errData = await response.json().catch(() => null);
            const errMsg = errData?.message || `Error ${response.status}`;
            alert('Failed to send notification: ' + errMsg);
        }
    } catch (err) {
        alert('Error: ' + err.message);
    }
};

window.loadNotifications = async () => {
    const container = document.getElementById('notifications-list-container');
    if (!container) return;
    
    container.innerHTML = '<div style="text-align: center; padding: 40px; color: var(--text-secondary);"><div class="loading">Loading notifications...</div></div>';
    
    try {
        const response = await fetchWithAuth('/api/notification');
        if (!response.ok) throw new Error('Failed to load');
        
        const result = await response.json();
        let data = result.data || [];
        
        if (!data || data.length === 0) {
            container.innerHTML = `
                <div style="text-align: center; padding: 40px; color: var(--text-secondary);">
                    <div style="font-size: 3rem; margin-bottom: 15px; opacity: 0.5;">📭</div>
                    <p>No new notifications at this time.</p>
                </div>
            `;
            if (typeof updateNotificationBadge === 'function') updateNotificationBadge();
            return;
        }
        
        container.innerHTML = '';
        data.forEach(notif => {
            const dateStr = new Date(notif.createdAt).toLocaleString();
            const unreadStyle = notif.isRead ? '' : 'border-left: 4px solid var(--accent); background: rgba(255,255,255,0.05);';
            let audienceText = notif.type === 'Broadcast' ? '📢 Sent to: All Employees' : '🔒 Sent to: Specific Person';
            if (notif.type === 'Personal') {
                if (notif.recipientName) {
                    audienceText += ` (${notif.recipientName})`;
                } else {
                    audienceText += ' (Only You)';
                }
            }
            const item = document.createElement('div');
            item.className = 'glass-card';
            item.style.cssText = `padding: 20px; ${unreadStyle} transition: all 0.2s;`;
            item.innerHTML = `
                <div style="display: flex; justify-content: space-between; align-items: flex-start; margin-bottom: 10px;">
                    <h3 style="margin: 0; color: var(--text-primary); font-size: 1.2rem;">
                        ${notif.isRead ? '' : '<span style="color: var(--accent); font-size: 0.8em; margin-right: 5px;">🔴</span>'}
                        ${notif.title}
                    </h3>
                    <span style="color: var(--text-secondary); font-size: 0.8rem;">${dateStr}</span>
                </div>
                <p style="color: var(--text-secondary); margin: 0 0 10px 0; line-height: 1.5; white-space: pre-wrap;">${notif.message}</p>
                <div style="font-size: 0.85rem; color: var(--accent); margin-bottom: 15px; font-weight: 500; display: flex; gap: 15px; flex-wrap: wrap;">
                    <span>👤 Sent by: ${notif.senderName || 'System'}</span>
                    <span>${audienceText}</span>
                </div>
                ${notif.isRead ? '' : `<button class="btn secondary-btn" style="padding: 4px 12px; font-size: 0.8rem;" onclick="markNotificationAsRead('${notif.id}')">Mark as Read</button>`}
            `;
            container.appendChild(item);
        });
        
        if (typeof updateNotificationBadge === 'function') updateNotificationBadge();
    } catch (err) {
        container.innerHTML = `<div style="text-align: center; padding: 20px; color: var(--danger);">Failed to load notifications.</div>`;
    }
};

window.markNotificationAsRead = async (id) => {
    try {
        await fetchWithAuth(`/api/notification/${id}/read`, { method: 'POST' }).catch(e => console.error(e));
        await loadNotifications(); // Reload list
    } catch (err) {
        console.error(err);
    }
};

window.updateNotificationBadge = async () => {
    try {
        const response = await fetchWithAuth('/api/notification');
        if (!response.ok) return;
        
        const result = await response.json();
        let data = result.data || [];
        
        const unreadCount = data.filter(n => !n.isRead).length;
        
        const badges = document.querySelectorAll('.notif-badge-counter');
        badges.forEach(badge => {
            if (unreadCount > 0) {
                badge.textContent = unreadCount;
                badge.classList.remove('hidden');
                badge.style.display = 'inline-block';
            } else {
                badge.style.display = 'none';
                badge.classList.add('hidden');
            }
        });
    } catch (err) {
        console.error("Failed to update notification badge", err);
    }
};

// Start checking periodically
setInterval(() => {
    if (window.currentUser) {
        window.updateNotificationBadge();
    }
}, 30000);
