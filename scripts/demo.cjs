const {chromium}=require('playwright-core');
const assert=require('node:assert/strict');
(async()=>{
  const browser=await chromium.launch({channel:'chrome'});
  try{
    const page=await browser.newPage({baseURL:'http://127.0.0.1:8090'});
    page.setDefaultTimeout(10000);
    const post=(url,data)=>page.request.post(url,{data,headers:{'X-Work':'1'}});
    const work=async()=> (await page.request.get('/api/work')).json();
    assert.equal((await page.request.get('http://127.0.0.1:8080/demo/accounts')).status(),404);
    assert.equal((await post('/demo/signin/unknown',{})).status(),400);
    await post('/demo/signin/admin',{});
    const state=await work();
    assert.equal(state.tickets.length,24);
    assert.equal(state.teams.length,3);
    assert.equal(state.areas.length,6);
    const profile=state.workspaces[0];
    assert.equal((await post('/api/workspace',{...profile,accent:'Unknown'})).status(),400);
    assert.equal((await post('/api/workspace',{...profile,name:'Test delivery'})).status(),200);
    assert.equal((await post('/api/workspace',profile)).status(),409);
    await post('/demo/signin/developer',{});
    assert.equal((await work()).tickets.length,16);
    assert.equal((await post('/api/workspace',profile)).status(),403);
    await page.context().clearCookies();
    await page.goto('/');
    await page.locator('.persona').filter({hasText:'Admin'}).click();
    await page.getByText('Workspace overview').waitFor();
    const capture=async name=>{
      const data=(await page.screenshot({type:'jpeg',quality:46})).toString('base64');
      for(let i=0;i<data.length;i+=3000) console.log('PREVIEW_'+name+' '+data.slice(i,i+3000));
    };
    await capture('overview');
    const tab=name=>page.getByRole('button',{name,exact:true}).click();
    await tab('Settings');
    await page.getByLabel('Workspace name').fill('Delivery studio');
    await page.getByLabel('Accent').selectOption('Indigo');
    await page.getByLabel('Landing page').selectOption('My Tasks');
    await tab('Save settings');
    await page.getByText('Workspace settings saved.').waitFor();
    await page.reload();
    await page.locator('main[data-accent="Indigo"]').waitFor();
    await page.locator('h2').filter({hasText:'My Tasks'}).waitFor();
    await page.locator('.brand').getByText('Delivery studio').waitFor();
    await tab('Sign out');
    await page.locator('.persona').filter({hasText:'Member'}).click();
    await page.locator('.row').first().waitFor();
    assert.equal(await page.getByRole('button',{name:'Settings',exact:true}).count(),0);
    await page.setViewportSize({width:390,height:844});
    for(const name of ['Dashboard','Board','Calendar','My Tasks']){
      await tab(name);
      await page.locator('.tabs button[aria-current="page"]').filter({hasText:name}).waitFor();
      assert.ok(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),name);
    }
  } finally {await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
