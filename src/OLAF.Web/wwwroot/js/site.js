(() => {
	const body=document.body;
	body.addEventListener('htmx:beforeSwap',event=>{
		if(event.detail.xhr.status===422){event.detail.shouldSwap=true;event.detail.isError=false;}
	});
	const sidebar=document.getElementById('sidebar'),menu=document.getElementById('mobileMenuButton'),close=document.getElementById('drawerCloseButton'),scrim=document.getElementById('mobileScrim'),collapse=document.getElementById('collapseSidebar');
	const setMenu=open=>{if(!sidebar||!menu||!scrim)return;sidebar.classList.toggle('mobile-open',open);body.classList.toggle('menu-open',open);scrim.classList.toggle('visible',open);menu.setAttribute('aria-expanded',String(open));menu.setAttribute('aria-label',open?'Close navigation':'Open navigation');};
	menu?.addEventListener('click',()=>setMenu(!sidebar.classList.contains('mobile-open')));
	close?.addEventListener('click',()=>setMenu(false));
	scrim?.addEventListener('click',event=>event.preventDefault());
	collapse?.addEventListener('click',()=>{body.classList.toggle('sidebar-collapsed');const state=body.classList.contains('sidebar-collapsed');collapse.setAttribute('aria-label',state?'Expand sidebar':'Collapse sidebar');const label=collapse.querySelector('.nav-label');if(label)label.textContent=state?'Expand sidebar':'Collapse sidebar';});
	window.addEventListener('resize',()=>{if(window.innerWidth>700)setMenu(false);});
	const customerDialog=document.getElementById('customerDialog'),customerContent=document.getElementById('customerDialogContent');
	const closeCustomer=()=>{if(customerDialog?.open)customerDialog.close();};
	body.addEventListener('htmx:afterSwap',event=>{
		if(event.detail.target===customerContent&&!customerDialog.open){customerDialog.showModal();customerContent.querySelector('input:not([type="hidden"])')?.focus();}
	});
	customerDialog?.addEventListener('cancel',event=>event.preventDefault());
	customerDialog?.addEventListener('click',event=>{if(event.target===customerDialog)event.preventDefault();if(event.target.closest('[data-close-customer-dialog]'))closeCustomer();});
	body.addEventListener('customerSaved',()=>{
		const caption=customerContent?.querySelector('[name="DisplayCaption"]')?.value;
		closeCustomer();
		const search=document.getElementById('customerSearch');
		if(caption&&search){search.value=caption;search.dispatchEvent(new Event('input',{bubbles:true}));}
	});
	const showCustomerError=form=>{const error=form.querySelector('#customerFormError');if(error){error.textContent='Customer could not be created. Please check the details and try again.';error.hidden=false;}};
	body.addEventListener('htmx:responseError',event=>{if(event.detail.elt.matches?.('#customerForm'))showCustomerError(event.detail.elt);});
	body.addEventListener('htmx:sendError',event=>{if(event.detail.elt.matches?.('#customerForm'))showCustomerError(event.detail.elt);});
	body.addEventListener('input',event=>{const form=event.target.closest?.('#customerForm');if(form){const error=form.querySelector('#customerFormError');if(error)error.hidden=true;}});
})();