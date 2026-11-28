// 1. Confirmation avant les actions sensibles : <form data-confirm="Message">
document.addEventListener('submit', function (e) {
    var msg = e.target.getAttribute('data-confirm');
    if (msg && !confirm(msg)) { e.preventDefault(); }
});

// 2. Les messages de succès / erreur disparaissent tout seuls après 7 secondes
window.addEventListener('load', function () {
    setTimeout(function () {
        document.querySelectorAll('.flash-message').forEach(function (el) {
            bootstrap.Alert.getOrCreateInstance(el).close();
        });
    }, 7000);
});
