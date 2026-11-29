(() => {
	const dialog = document.getElementById('customerManagementDialog');
	if (!dialog) return;

	document.addEventListener('customerEditorLoaded', () => {
		if (!dialog.open) dialog.showModal();
		dialog.querySelector('input:not([type="hidden"])')?.focus();
	});

	document.addEventListener('customerSaved', () => {
		if (dialog.open) dialog.close();
	});

	dialog.addEventListener('click', event => {
		if (event.target === dialog) event.preventDefault();
		if (event.target.closest('[data-close-customer-dialog]')) dialog.close();
	});

	dialog.addEventListener('cancel', event => event.preventDefault());
})();
