const {chromium}=require('playwright-core');
(async()=>{
const browser=await chromium.launch({channel:'chrome'});
try{
const p=await browser.newPage({baseURL:'http://127.0.0.1:8090',viewport:{width:1540,height:1030}});
p.setDefaultTimeout(7000);
async function snap(key){
 await p.evaluate(async()=>{if(window.scrollY<10)window.scrollTo(0,0);await document.fonts.ready});
 await p.waitForTimeout(350);
 const b=await p.screenshot({path:'screenshots/'+key+'.jpg',type:'jpeg',quality:91,animations:'disabled'});
 for(const s of b.toString('base64').match(/.{1,3600}/g))console.log('CAP_'+key+' '+s);
}
async function go(s){await p.evaluate(()=>window.scrollTo(0,0));await p.locator('.route select').selectOption(s);await p.waitForTimeout(300)}
await p.goto('/');
await p.locator('.persona').first().waitFor();
await snap('roles');
await p.locator('.persona').filter({hasText:'Admin'}).click();
await p.getByText('Workspace overview').waitFor();
await snap('dashboard');
for(const [s,key] of [['Portfolio','portfolio'],['Board','board'],['Planning','planning'],['Gantt','gantt'],['Capacity','capacity'],['Reports','reports'],['Roadmap','roadmap']]){
 try{
 await go(s);
 if(s==='Board'){
 const state=await (await p.request.get('/api/work')).json();
 const team=state.teams.find(t=>t.name==='Document Services');
 const area=state.areas.filter(a=>a.teams.includes(team.id)).sort((a,b)=>state.tickets.filter(t=>t.areaId===b.id).length-state.tickets.filter(t=>t.areaId===a.id).length)[0];
 await p.locator('.content > section select').nth(0).selectOption(team.id);
 await p.locator('.content > section select').nth(1).selectOption(area.id);
 }
 await snap(key);
 if(s==='Portfolio'){await p.locator('[data-compare]').first().check();await p.locator('[data-compare]').nth(1).check();await p.locator('[data-compare]').nth(2).check();await p.locator('[data-compare-tools]').evaluate(el=>el.scrollIntoView());await snap('comparison');}
 if(s==='Board'){await p.locator('.board .card').first().click();await snap('task');await p.keyboard.press('Escape')}
 }catch(e){console.log('SKIPPED',key,e.message.slice(0,220));await p.keyboard.press('Escape')}
}
await p.context().clearCookies();await p.reload();
await p.locator('.persona').filter({hasText:'Meron'}).click();
await p.locator('.route select').waitFor();
await go('My Tasks');await snap('tasks');
await p.setViewportSize({width:390,height:844});await snap('mobile');await p.locator('.slices').first().evaluate(el=>el.scrollIntoView());await snap('mobilelist');
await go('Dashboard');await snap('mobilehome');
}finally{await browser.close()}
})().catch(err=>{console.error(err);process.exitCode=1});