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
  } finally {await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
