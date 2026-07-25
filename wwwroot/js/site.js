// Theme management
const saved = localStorage.getItem('theme');
if (saved === 'dark') document.documentElement.classList.add('dark');
const t = document.getElementById('themeToggle');
if (t) {
    t.checked = document.documentElement.classList.contains('dark');
    t.onchange = () => {
        document.documentElement.classList.toggle('dark', t.checked);
        localStorage.setItem('theme', t.checked ? 'dark' : 'light');
    };
}

// Mobile sidebar
document.getElementById('menu')?.addEventListener('click', () =>
    document.querySelector('.sidebar')?.classList.toggle('open')
);

// Tab system
document.querySelectorAll('.tab').forEach(b => b.onclick = () => {
    document.querySelectorAll('.tab, .tabpane').forEach(x => x.classList.remove('active'));
    b.classList.add('active');
    document.getElementById(b.dataset.tab)?.classList.add('active');
});

// Counter animation
document.querySelectorAll('[data-counter]').forEach(el => {
    const target = Number(el.textContent.replace(/[^0-9.]/g, ''));
    if (!Number.isFinite(target)) return;
    let start = 0, steps = 28, inc = target / steps;
    const suffix = el.textContent.includes('%') ? '%' : '';
    const tick = () => {
        start += inc;
        if (start >= target) { el.textContent = target + suffix; return; }
        el.textContent = Math.round(start * 10) / 10 + suffix;
        requestAnimationFrame(tick);
    };
    tick();
});

// CNIC formatting
document.querySelectorAll('.cnic-input').forEach(input => {
    const format = () => {
        const digits = input.value.replace(/\D/g, '').slice(0, 13);
        const parts = [digits.slice(0, 5), digits.slice(5, 12), digits.slice(12, 13)].filter(Boolean);
        input.value = parts.join('-');
    };
    input.addEventListener('input', format);
    format();
});

// Login form
document.getElementById('loginForm')?.addEventListener('submit', () => {
    const btn = document.getElementById('loginSubmit');
    if (btn) { btn.disabled = true; btn.querySelector('span').textContent = 'Signing in...'; }
});

// Toast notification auto-hide
document.querySelectorAll('.toast-wrap .toast').forEach(toast => {
    setTimeout(() => { toast.style.opacity = '0'; setTimeout(() => toast.remove(), 300); }, 4000);
});

// Delete confirmation
document.querySelectorAll('[data-confirm]').forEach(el => {
    el.addEventListener('click', e => {
        if (!confirm(el.dataset.confirm || 'Are you sure you want to proceed?')) e.preventDefault();
    });
});

// Print handler
document.querySelectorAll('[data-print]').forEach(el => {
    el.addEventListener('click', () => window.print());
});

// Chart.js integration
function charts(labels, data, marks) {
    if (typeof Chart === 'undefined' || !window.pie || !window.bar || !window.line) return;

    const textColor = getComputedStyle(document.documentElement).getPropertyValue('--text').trim() || '#102033';
    const base = {
        responsive: true,
        plugins: {
            legend: { labels: { color: textColor, font: { family: 'Inter, sans-serif' } } },
            tooltip: { backgroundColor: textColor === '#e5eefc' ? '#1e293b' : '#1e293b', titleColor: '#fff', bodyColor: '#e2e8f0' }
        },
        animation: { duration: 900, easing: 'easeOutQuart' }
    };

    new Chart(pie, {
        type: 'doughnut',
        data: {
            labels: ['Below 50', '50-74', '75+'],
            datasets: [{ data: marks, backgroundColor: ['#ef4444', '#f59e0b', '#22c55e'], borderWidth: 0 }]
        },
        options: { ...base, cutout: '55%' }
    });

    new Chart(bar, {
        type: 'bar',
        data: {
            labels,
            datasets: [{
                label: 'Students',
                data,
                backgroundColor: labels.map((_, i) => ['#2563eb', '#7c3aed', '#14b8a6', '#f59e0b', '#ef4444', '#06b6d4', '#8b5cf6', '#10b981', '#f97316'][i % 9]),
                borderRadius: 4
            }]
        },
        options: {
            ...base,
            plugins: { legend: { display: false } },
            scales: {
                x: { ticks: { color: textColor } },
                y: { beginAtZero: true, ticks: { stepSize: 1, color: textColor } }
            }
        }
    });

    new Chart(line, {
        type: 'line',
        data: {
            labels: ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'],
            datasets: [{
                label: 'Attendance %',
                data: [88, 91, 87, 94, 92, 96],
                borderColor: '#14b8a6',
                backgroundColor: 'rgba(20, 184, 166, 0.1)',
                fill: true,
                tension: 0.35,
                pointBackgroundColor: '#14b8a6',
                pointRadius: 4
            }]
        },
        options: {
            ...base,
            scales: {
                x: { ticks: { color: textColor } },
                y: { beginAtZero: true, max: 100, ticks: { color: textColor, callback: v => v + '%' } }
            }
        }
    });
}
