(function () {
    var timerNum  = document.getElementById('timer-num');
    var timerFill = document.getElementById('timer-fill');
    if (!timerNum || !timerFill) return;

    var total   = parseInt(timerNum.dataset.total   || '30');
    var current = parseInt(timerNum.dataset.current || '30');

    // Revealed төлөвийг container div-ээс уншина
    var container = document.querySelector('[data-revealed]');
    var revealed  = container && container.dataset.revealed === 'true';
    if (revealed) return;

    function tick() {
        if (current <= 0) {
            var f = document.getElementById('timeout-form');
            if (f) f.submit();
            return;
        }
        current--;
        timerNum.textContent = current;

        var pct = (current / total) * 100;
        timerFill.style.width = pct + '%';

        timerFill.className = 'timer-fill ' +
            (pct > 50 ? 'timer-green' : pct > 25 ? 'timer-yellow' : 'timer-red');
        timerNum.className = 'timer-num ' +
            (pct > 50 ? 'text-green'  : pct > 25 ? 'text-gold'    : 'text-red');

        setTimeout(tick, 1000);
    }

    setTimeout(tick, 1000);
})();
