// منع لصق أو إفلات أي محتوى داخل حقول كلمة المرور (الدخول والتسجيل).
(function () {
    function isPasswordField(target) {
        return target && typeof target.closest === 'function' && target.closest('.no-paste-field') !== null;
    }

    document.addEventListener('paste', function (event) {
        if (isPasswordField(event.target)) {
            event.preventDefault();
        }
    }, true);

    document.addEventListener('drop', function (event) {
        if (isPasswordField(event.target)) {
            event.preventDefault();
        }
    }, true);

    // بعض المتصفحات تولّد beforeinput بدون حدث paste.
    document.addEventListener('beforeinput', function (event) {
        if ((event.inputType === 'insertFromPaste' || event.inputType === 'insertFromDrop') &&
            isPasswordField(event.target)) {
            event.preventDefault();
        }
    }, true);
})();
