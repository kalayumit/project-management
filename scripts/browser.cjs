const { chromium } = require('playwright-core');
const assert = require('node:assert/strict');
(async () => {
  const browser = await chromium.launch({channel:'chrome', headless:true});
  try {
    const page = await browser.newPage({baseURL:'http://127.0.0.1:8080'});
    page.setDefaultTimeout(10000);
    page.on('pageerror', e => console.error(e.message));
    const post = async (url,data) => {
      const r = await page.request.post(url,{headers:{'X-Work':'1'},data});
      assert.ok(r.ok(),url+' '+r.status());
      return r;
    };
    await post('/test/lead',{});
    const work = await (await page.request.get('/api/work')).json();
    const product = work.areas.find(a=>a.kind==='Product');
    const teamId = product.teams[0];
    const assignee = work.members.find(m=>m.teamId===teamId && m.name==='developer').id;
    const input = {teamId,areaId:product.id,assignee,title:'Browser task',description:'',
      priority:'Urgent',kind:'Task',status:'Backlog',due:'2027-01-03'};
    const task = await (await post('/api/tickets',input)).json();
    await post('/test/developer',{});
    await page.goto('/');
    const row = page.locator('.row').filter({hasText:input.title});
    await row.waitFor();
    await page.getByLabel('Due by').fill('2027-01-01');
    await row.waitFor({state:'hidden'});
    await page.getByText('Clear',{exact:true}).click();
    await row.click();
    await page.getByRole('button',{name:'Board',exact:true}).click();
    await page.locator('.card').filter({hasText:input.title}).click();
    await page.locator('select[aria-label="Status"]').selectOption({label:'To Do'});
    await page.getByRole('button',{name:'Save',exact:true}).click();
    await page.locator('article').waitFor({state:'hidden'});
    await page.reload();
    await row.filter({hasText:'To Do'}).waitFor();
    await page.getByRole('button',{name:/Inbox/}).click();
    await page.getByText('Assigned · Browser task').click();
    await page.locator('textarea[aria-label="Comment"]').fill('Browser comment');
    await page.getByText('Post comment',{exact:true}).click();
    await page.locator('article p').filter({hasText:'Browser comment'}).waitFor();
    await post('/test/lead',{});
    await post('/api/tickets',{...task,revision:2,assignee:null});
    await post('/test/developer',{});
    await page.reload();
    await page.getByRole('button',{name:/My Tasks/}).waitFor();
    assert.equal(await row.count(),0);
    await page.getByRole('button',{name:'Planning',exact:true}).click();
    await page.getByLabel('Planning team').selectOption(teamId);
    await page.locator('.planning').filter({hasText:'Planned delivery'}).waitFor();
    await page.getByRole('button',{name:'Reports',exact:true}).click();
    await page.getByLabel('Report product').selectOption(product.id);
    // The linked project, three planned items and the browser task each count once.
    for (const [metric,count] of Object.entries({Open:4,Blocked:2,Overdue:2,Unassigned:2,Done:1})) {
      const button=page.locator('.metrics button').filter({hasText:metric});
      await button.click();
      await page.getByRole('heading',{name:metric+' · '+count,exact:true}).waitFor();
      assert.equal(Number(await button.locator('b').innerText()),count,metric);
      assert.equal(await page.locator('.report').count(),count,metric);
    }
    await page.getByLabel('Report project').selectOption(work.areas.find(a=>a.productId===product.id).id);
    await page.locator('.metrics button').filter({hasText:'Open'}).click();
    await page.getByRole('heading',{name:'Open · 1',exact:true}).waitFor();
    assert.equal(await page.locator('.report').count(),1);
    assert.equal(await page.getByText('Administration',{exact:true}).count(),0);
    await post('/test/lead',{});
    await page.reload();
    await page.getByText('Administration',{exact:true}).click();
    await page.getByPlaceholder('Team name').fill('Pilot QA');
    await page.getByText('Create team',{exact:true}).click();
    await page.getByText('Add to Pilot QA').waitFor();
    await page.getByLabel('Display name').fill('Browser reviewer');
    await page.getByLabel('Keycloak subject').fill('qa-user');
    await page.getByText('Add member',{exact:true}).click();
    const person=page.locator('.member').filter({hasText:'Browser reviewer'});
    await person.locator('select').selectOption('Viewer');
    await Promise.all([page.waitForResponse(r=>r.url().endsWith('/access')&&r.status()===204),
      person.getByText('Save role').click()]);
    page.on('dialog', dialog=>dialog.accept());
    await person.getByText('Suspend',{exact:true}).click();
    await person.getByText('Suspended',{exact:true}).waitFor();
    await person.getByText('Restore',{exact:true}).click();
    await person.getByText('Active',{exact:true}).waitFor();
    await page.setViewportSize({width:390,height:844});
    await page.getByLabel('Search members').fill('Browser reviewer');
    await page.getByText('Members · 1',{exact:true}).waitFor();
    assert.ok(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth));
    const saved=await (await page.request.get('/api/work')).json();
    assert.ok(saved.members.some(m=>m.name==='Browser reviewer'&&m.role==='Viewer'&&m.active));
  } finally { await browser.close(); }
})().catch(e=>{ console.error(e); process.exitCode=1; });
