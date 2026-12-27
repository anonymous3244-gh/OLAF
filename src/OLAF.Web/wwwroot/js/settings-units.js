(() => {
	const editor = document.getElementById('checklistEditor');
	if (!editor) return;
	const template = document.getElementById('checklistItemTemplate');
	const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
	const addControls = item => {
		if (item.querySelector('.checklist-order')) return;
		const controls = document.createElement('span');
		controls.className = 'checklist-order';
		controls.innerHTML = '<button type="button" data-move="up" aria-label="Move step up">↑</button><button type="button" data-move="down" aria-label="Move step down">↓</button>';
		item.querySelector('.checklist-drag')?.after(controls);
	};
	const reindex = () => editor.querySelectorAll('.checklist-editor-item').forEach((item, index) => {
		addControls(item);
		item.querySelectorAll('[name], [data-field]').forEach(input => {
			const field = input.dataset.field || input.name.match(/\.([^.]+)$/)?.[1];
			if (field) input.name = `Checklist[${index}].${field}`;
		});
	});
	const add = () => { editor.append(template.content.firstElementChild.cloneNode(true)); reindex(); };
	document.getElementById('addChecklistStep')?.addEventListener('click', add);
	editor.addEventListener('click', event => {
		const move = event.target.closest('[data-move]');
		if (move) {
			const item = move.closest('.checklist-editor-item');
			if (move.dataset.move === 'up' && item.previousElementSibling) editor.insertBefore(item, item.previousElementSibling);
			if (move.dataset.move === 'down' && item.nextElementSibling) editor.insertBefore(item.nextElementSibling, item);
			reindex();
			return;
		}
		if (event.target.closest('.checklist-remove')) { event.target.closest('.checklist-editor-item').remove(); reindex(); }
	});
	editor.addEventListener('change', async event => {
		const input = event.target.closest('[data-reference-upload]');
		if (!input?.files?.length) return;
		const item = input.closest('.checklist-editor-item');
		const status = item.querySelector('.checklist-photo-status');
		status.textContent = 'Uploading…';
		const form = new FormData();
		form.append('photo', input.files[0]);
		try {
			const response = await fetch('/Settings/UploadReferencePhoto', { method: 'POST', headers: { RequestVerificationToken: token }, body: form });
			if (!response.ok) throw new Error(await response.text());
			const dataUrl = await response.text();
			item.querySelector('[data-reference-value]').value = dataUrl;
			const preview = item.querySelector('[data-reference-preview]');
			preview.src = dataUrl; preview.hidden = false;
			item.querySelector('.checklist-photo-control label').firstChild.textContent = 'Change photo';
			status.textContent = 'Photo ready';
		} catch (error) { status.textContent = error.message || 'Upload failed'; }
		input.value = '';
	});
	let dragged = null;
	editor.addEventListener('dragstart', event => { dragged = event.target.closest('.checklist-editor-item'); if (dragged) event.dataTransfer.effectAllowed = 'move'; });
	editor.addEventListener('dragover', event => {
		if (!dragged) return;
		event.preventDefault();
		const target = event.target.closest('.checklist-editor-item');
		if (target && target !== dragged) {
			const rect = target.getBoundingClientRect();
			editor.insertBefore(dragged, event.clientY < rect.top + rect.height / 2 ? target : target.nextSibling);
		}
	});
	editor.addEventListener('dragend', () => { dragged = null; reindex(); });
	reindex();
})();
