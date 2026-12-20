/* Catálogo para compartir: PDF con portada y fichas (6 por página) de los juguetes disponibles, con su foto y el precio elegido.
   Se dibuja en el navegador (canvas) y se arma el PDF aquí mismo, sin librerías ni internet: cada página es una imagen JPEG.
   Solo usa datos capturados: nombre, categoría, condición, piezas disponibles, foto y el precio elegido: al público (objetivo o, si no hay, el sugerido),
   intermediario (mínimo + 50 %), manual (escrito por juguete solo para el catálogo; no modifica los precios guardados) o sin precios. */
(function(){
'use strict';
var PC=window.PC,esc=PC.esc,money=PC.money,num=PC.num,fld=PC.fld,head=PC.head;
var TIPOS={publico:{t:'Al público',ay:'Tu precio objetivo (o, si no tiene, el sugerido).'},
  interm:{t:'Intermediario',ay:'Precio mínimo + 50 %, redondeado al peso hacia arriba. Útil para revendedores.'},
  manual:{t:'Manual',ay:'Escribe el precio de cada juguete; se guarda solo para el catálogo, no cambia sus precios.'},
  ninguno:{t:'Sin precios',ay:'El catálogo no muestra ningún precio (ni en la portada ni en las fichas). Se pueden incluir todos los juguetes disponibles.'}};
var PREF='pallet-catalogo-prefs',W=1240,H=1754;          // A4 vertical a 150 ppp
var SANS='Inter, "Segoe UI", Roboto, Arial, sans-serif';
var COLORES=['#7C3AED','#EC4899','#F97316','#0EA5E9','#10B981','#EAB308','#EF4444','#6366F1'];
function prefs(){try{return JSON.parse(localStorage.getItem(PREF)||'{}')}catch(e){return {}}}
function guardar(o){try{localStorage.setItem(PREF,JSON.stringify(Object.assign(prefs(),o)))}catch(e){}}
function d(){return PC.datos()}
var MESES=['Enero','Febrero','Marzo','Abril','Mayo','Junio','Julio','Agosto','Septiembre','Octubre','Noviembre','Diciembre'];

/** Juguetes con piezas disponibles (sin contar vendidas ni apartadas), con su precio al público (objetivo o sugerido)
    y su precio intermediario (mínimo + 50 %, redondeado hacia arriba al peso). */
function juguetes(){var D=d();return Object.keys(D.D.productos).map(function(id){var p=Object.assign({id:id},D.D.productos[id]),x=D.PRECIOS[id]||{};
    var disp=Math.max(0,(+p.cantidad||0)-PC.vendidasDe(id)),pr=+p.precioObjetivo>0?+p.precioObjetivo:(x.ok&&+x.sugerido>0?+x.sugerido:0);
    var ls=PC.lotesDe(id).filter(function(l){return l.comercializable&&l.cantidad>0}).sort(function(a,b){return b.cantidad-a.cantidad});
    var mn=x.ok&&+x.minimo>0?+x.minimo:+p.precioMinimo||0,it=mn>0?Math.ceil(PC.precioIntermediario(mn)):0;
    var f=PC.imgsDe(id)[0];return {p:p,disp:disp,precio:pr,publico:pr,interm:it,cond:ls.length?PC.condNombre(ls[0].condicion):'Nuevo',foto:f?f.url:'',cat:String(p.categoria||'').trim(),desc:descBreve(p)}})
  .filter(function(j){return j.disp>0})
  .sort(function(a,b){return (!a.cat)-(!b.cat)||a.cat.localeCompare(b.cat,'es')||String(a.p.nombre).localeCompare(String(b.p.nombre),'es')})}
/** Descripción breve (máx. ~140 caracteres): primera frase de la descripción comercial o, si no hay, las características. Nunca se inventa. */
function descBreve(p){var t=p.descripcionComercial?String(p.descripcionComercial).replace(/\s+/g,' ').trim():String(p.caracteristicas||'').split(/\r?\n|;|•/).map(function(s){return s.replace(/^[\s\-–*✓✔]+/,'').trim()}).filter(Boolean).join(' · ');
  if(!t)return '';var m=t.match(/^.{25,140}?[.!?](\s|$)/);t=m?m[0].trim():t;return t.length>140?t.slice(0,140).replace(/\s+\S*$/,'')+'…':t}
function colorDe(cat){var s=0;String(cat||'').split('').forEach(function(c){s=(s*31+c.charCodeAt(0))|0});return COLORES[Math.abs(s)%COLORES.length]}

/* ---------- dibujo ---------- */
function rr(x,X,Y,w,h,r){r=Math.max(0,Math.min(r,w/2,h/2));x.beginPath();x.moveTo(X+r,Y);x.arcTo(X+w,Y,X+w,Y+h,r);x.arcTo(X+w,Y+h,X,Y+h,r);x.arcTo(X,Y+h,X,Y,r);x.arcTo(X,Y,X+w,Y,r);x.closePath()}
function fuente(x,peso,px){x.font=peso+' '+Math.round(px)+'px '+SANS}
function partir(x,t,maxW){var w=String(t||'').split(/\s+/).filter(Boolean),L=[],c='';w.forEach(function(s){var pr=c?c+' '+s:s;if(x.measureText(pr).width>maxW&&c){L.push(c);c=s}else c=pr});if(c)L.push(c);return L}
function ajustar(x,t,maxW,maxL,px,minPx,peso){var L;for(var s=px;s>=minPx;s-=2){fuente(x,peso,s);L=partir(x,t,maxW);if(L.length<=maxL&&L.every(function(l){return x.measureText(l).width<=maxW}))return {L:L,px:s}}
  fuente(x,peso,minPx);L=partir(x,t,maxW);if(L.length>maxL){L=L.slice(0,maxL);L[maxL-1]=L[maxL-1].replace(/\s*\S*$/,'')+'…'}
  L=L.map(function(l){while(x.measureText(l).width>maxW&&l.length>2)l=l.slice(0,-2)+'…';return l});return {L:L,px:minPx}}
function cargar(url){return new Promise(function(ok){if(!url)return ok(null);var i=new Image();i.onload=function(){ok(i)};i.onerror=function(){ok(null)};i.src=url})}
function foto(x,img,X,Y,w,h,pad){if(!img)return false;var s=Math.min((w-2*pad)/img.width,(h-2*pad)/img.height),iw=img.width*s,ih=img.height*s;x.drawImage(img,X+(w-iw)/2,Y+(h-ih)/2,iw,ih);return true}
function confeti(x,n,seed,zona){var s=seed||7;function r(){s=(s*9301+49297)%233280;return s/233280}
  for(var i=0;i<n;i++){var X=zona[0]+r()*zona[2],Y=zona[1]+r()*zona[3],t=8+r()*18;x.fillStyle=COLORES[i%COLORES.length];x.globalAlpha=0.55;
    if(i%3===0){x.beginPath();x.arc(X,Y,t/2,0,7);x.fill()}else if(i%3===1){x.save();x.translate(X,Y);x.rotate(r()*6);x.fillRect(-t/2,-t/4,t,t/2);x.restore()}
    else{x.beginPath();x.moveTo(X,Y-t/2);x.lineTo(X+t/2,Y+t/2);x.lineTo(X-t/2,Y+t/2);x.closePath();x.fill()}}x.globalAlpha=1}

function portada(o,J,imgs){var c=document.createElement('canvas');c.width=W;c.height=H;var x=c.getContext('2d');
  var g=x.createLinearGradient(0,0,W,H);g.addColorStop(0,'#5B21B6');g.addColorStop(0.55,'#DB2777');g.addColorStop(1,'#F97316');x.fillStyle=g;x.fillRect(0,0,W,H);
  x.fillStyle='rgba(255,255,255,.08)';[[W*0.85,H*0.08,260],[W*0.1,H*0.45,200],[W*0.9,H*0.62,160]].forEach(function(k){x.beginPath();x.arc(k[0],k[1],k[2],0,7);x.fill()});
  confeti(x,70,11,[0,0,W,H]);
  // título
  x.fillStyle='#FDE047';fuente(x,800,40);x.fillText((o.subtitulo||'').toUpperCase(),90,190);
  x.fillStyle='#fff';var t=ajustar(x,o.titulo||'Catálogo de juguetes',W-180,3,130,64,900);t.L.forEach(function(l,i){x.fillText(l,90,320+i*t.px*1.05)});
  var y=320+t.L.length*t.px*1.05+20;
  var cats=J.map(function(j){return j.cat}).filter(function(c,i,a){return c&&a.indexOf(c)===i});
  fuente(x,800,40);var pill=num(J.length)+' juguete'+(J.length===1?'':'s'),pw=x.measureText(pill).width+70;
  x.fillStyle='#fff';rr(x,90,y,pw,84,42);x.fill();x.fillStyle='#BE185D';x.textBaseline='middle';x.fillText(pill,125,y+43);x.textBaseline='alphabetic';y+=130;
  if(cats.length){fuente(x,600,30);x.fillStyle='rgba(255,255,255,.92)';var ct=ajustar(x,cats.slice(0,10).join('  ·  ')+(cats.length>10?'  ·  y más':''),W-180,2,32,24,600);ct.L.forEach(function(l,i){x.fillText(l,90,y+i*ct.px*1.35)})}
  // collage de fotos (marcos tipo instantánea)
  var con=J.filter(function(j,i){return imgs[i]}).slice(0,6),P=[[0.22,0.585,-0.07],[0.50,0.575,0.05],[0.78,0.59,-0.04],[0.22,0.80,0.05],[0.50,0.81,-0.05],[0.78,0.80,0.06]];
  var s=300;con.forEach(function(j,k){var pos=P[k],im=imgs[J.indexOf(j)];x.save();x.translate(W*pos[0],H*pos[1]);x.rotate(pos[2]);
    x.shadowColor='rgba(0,0,0,.35)';x.shadowBlur=30;x.shadowOffsetY=12;x.fillStyle='#fff';x.fillRect(-s/2,-s/2,s,s+60);x.shadowColor='transparent';
    x.fillStyle='#F8FAFC';x.fillRect(-s/2+18,-s/2+18,s-36,s-36);foto(x,im,-s/2+18,-s/2+18,s-36,s-36,8);
    if(j.precio>0){x.fillStyle='#BE185D';fuente(x,900,34);x.textAlign='center';x.fillText(money(j.precio),0,s/2+40)}x.textAlign='left';x.restore()});
  if(!con.length){fuente(x,700,44);x.fillStyle='rgba(255,255,255,.9)';x.fillText('¡Juguetes para todas las edades!',90,H*0.7)}
  return c}

function pagina(o,items,imgs,n,total){var c=document.createElement('canvas');c.width=W;c.height=H;var x=c.getContext('2d');
  x.fillStyle='#FFF7ED';x.fillRect(0,0,W,H);confeti(x,26,n*13,[0,170,W,H-240]);
  var g=x.createLinearGradient(0,0,W,0);g.addColorStop(0,'#7C3AED');g.addColorStop(1,'#EC4899');x.fillStyle=g;x.fillRect(0,0,W,150);
  x.fillStyle='#fff';var t=ajustar(x,o.titulo||'Catálogo de juguetes',W-360,1,52,30,900);x.textBaseline='middle';x.fillText(t.L[0],60,75);
  fuente(x,700,30);x.textAlign='right';x.fillStyle='#FDE047';x.fillText(o.subtitulo||'',W-60,75);x.textAlign='left';x.textBaseline='alphabetic';
  var mx=50,gap=24,cw=(W-2*mx-2*gap)/3,top=190,ch=(H-top-110-gap)/2;   // 3 columnas × 2 filas
  items.forEach(function(j,k){var X=mx+(k%3)*(cw+gap),Y=top+Math.floor(k/3)*(ch+gap),col=colorDe(j.cat),im=imgs[k],pad=22;
    x.save();x.shadowColor='rgba(15,23,42,.14)';x.shadowBlur=24;x.shadowOffsetY=8;x.fillStyle='#fff';rr(x,X,Y,cw,ch,26);x.fill();x.restore();
    x.save();rr(x,X,Y,cw,ch,26);x.clip();x.fillStyle=col;x.fillRect(X,Y,cw,10);
    var fh=Math.round(ch*0.48);x.fillStyle='#F8FAFC';x.fillRect(X,Y+10,cw,fh-10);
    if(!foto(x,im,X,Y+10,cw,fh-10,18)){x.fillStyle='#CBD5E1';fuente(x,600,26);x.textAlign='center';x.fillText('Foto próximamente',X+cw/2,Y+fh/2+8);x.textAlign='left'}
    x.restore();
    var y=Y+fh+16;
    if(j.cat){fuente(x,800,20);var cat=j.cat.toUpperCase(),cwid=Math.min(x.measureText(cat).width+28,cw-2*pad);x.fillStyle=col;x.globalAlpha=0.14;rr(x,X+pad,y,cwid,36,18);x.fill();x.globalAlpha=1;
      x.fillStyle=col;var ca=ajustar(x,cat,cwid-28,1,20,14,800);x.textBaseline='middle';x.fillText(ca.L[0],X+pad+14,y+19);x.textBaseline='alphabetic';y+=48}
    // renglón inferior: condición (arriba) y precio; el nombre y la descripción siempre quedan encima
    var pie=Y+ch-84,lim=pie-40;
    x.fillStyle='#0F172A';var nm=ajustar(x,j.p.nombre,cw-2*pad,2,30,20,800),lh=nm.px*1.18;
    nm.L.forEach(function(l,i){x.fillText(l,X+pad,y+nm.px+i*lh)});y+=nm.px+(nm.L.length-1)*lh+12;
    if(j.desc){fuente(x,400,22);var dl=Math.max(0,Math.min(4,Math.floor((lim-y)/28)));
      if(dl){x.fillStyle='#475569';var de=ajustar(x,j.desc,cw-2*pad,dl,22,17,400),dlh=de.px*1.3;de.L.forEach(function(l,i){x.fillText(l,X+pad,y+de.px+i*dlh)})}}
    x.fillStyle='#64748B';var cd=ajustar(x,j.cond,cw-2*pad,1,21,16,600);x.fillText(cd.L[0],X+pad,pie-8);
    if(j.precio>0){var pr=money(j.precio);var pz=ajustar(x,pr,cw-2*pad-44,1,46,28,900),pw=x.measureText(pr).width+44;x.fillStyle=col;rr(x,X+cw-pw-pad+6,pie+6,pw,64,32);x.fill();
      x.fillStyle='#fff';x.textBaseline='middle';x.fillText(pr,X+cw-pw-pad+28,pie+39);x.textBaseline='alphabetic'}
  });
  fuente(x,600,24);x.fillStyle='#94A3B8';x.textAlign='center';x.fillText('Página '+n+' de '+total,W/2,H-46);x.textAlign='left';
  return c}

/* ---------- PDF mínimo: una imagen JPEG por página (tamaño A4) ---------- */
function bytesJpeg(canvas){var b=atob(canvas.toDataURL('image/jpeg',0.85).split(',')[1]),u=new Uint8Array(b.length);for(var i=0;i<b.length;i++)u[i]=b.charCodeAt(i);return u}
function armarPdf(canvases){
  var enc=new TextEncoder(),partes=[],largo=0,offs=[];
  function put(s){var u=typeof s==='string'?enc.encode(s):s;partes.push(u);largo+=u.length}
  var n=canvases.length,pw=595.28,ph=841.89;
  put('%PDF-1.4\n%\xE2\xE3\xCF\xD3\n'.replace(/[\u0080-ÿ]/g,'*'));
  function obj(i,cuerpo){offs[i]=largo;put(i+' 0 obj\n');cuerpo();put('\nendobj\n')}
  obj(1,function(){put('<< /Type /Catalog /Pages 2 0 R >>')});
  var kids=[];for(var k=0;k<n;k++)kids.push((3+k*3)+' 0 R');
  obj(2,function(){put('<< /Type /Pages /Kids ['+kids.join(' ')+'] /Count '+n+' >>')});
  canvases.forEach(function(c,k){var pg=3+k*3,ct=pg+1,im=pg+2,jp=bytesJpeg(c),cs='q '+pw+' 0 0 '+ph+' 0 0 cm /Im0 Do Q';
    obj(pg,function(){put('<< /Type /Page /Parent 2 0 R /MediaBox [0 0 '+pw+' '+ph+'] /Resources << /XObject << /Im0 '+im+' 0 R >> >> /Contents '+ct+' 0 R >>')});
    obj(ct,function(){put('<< /Length '+cs.length+' >>\nstream\n'+cs+'\nendstream')});
    obj(im,function(){put('<< /Type /XObject /Subtype /Image /Width '+c.width+' /Height '+c.height+' /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length '+jp.length+' >>\nstream\n');put(jp);put('\nendstream')})});
  var total=3+n*3,xref=largo;put('xref\n0 '+total+'\n0000000000 65535 f \n');
  for(var i=1;i<total;i++)put(String(offs[i]).padStart(10,'0')+' 00000 n \n');
  put('trailer\n<< /Size '+total+' /Root 1 0 R >>\nstartxref\n'+xref+'\n%%EOF');
  return new Blob(partes,{type:'application/pdf'})}

/** Genera las páginas (portada + fichas de 6 en 6). */
function generar(o,J,avance){
  return Promise.all(J.map(function(j){return cargar(j.foto)})).then(function(imgs){
    var paginas=[portada(o,J,imgs)],total=Math.ceil(J.length/6);
    for(var i=0;i<total;i++){paginas.push(pagina(o,J.slice(i*6,i*6+6),imgs.slice(i*6,i*6+6),i+1,total));if(avance)avance(i+1,total)}
    return paginas})}

function archivoDe(t){return (String(t||'catalogo').normalize('NFD').replace(/[̀-ͯ]/g,'').replace(/[^A-Za-z0-9]+/g,'-').replace(/^-|-$/g,'').toLowerCase().slice(0,50)||'catalogo')+'.pdf'}

/* ---------- ventana ---------- */
function abrir(){
  var J=juguetes(),pr=prefs(),hoy=new Date(),sub=MESES[hoy.getMonth()]+' '+hoy.getFullYear(),quitados={},tipo=TIPOS[pr.tipo]?pr.tipo:'publico',manual=Object.assign({},pr.manual||{});
  (pr.quitados||[]).forEach(function(id){quitados[id]=1});
  if(!J.length){PC.toast('No hay juguetes con piezas disponibles para el catálogo');return}
  PC.openModal(head('Catálogo para compartir')+
    '<div class="catx"><p class="small muted" style="margin:0">PDF con portada y fichas de los juguetes <b>disponibles</b> (sin agotados ni apartados), con su foto, una descripción breve (de su descripción comercial o características) y el precio que elijas (o sin precios). Quita los que no quieras incluir.</p>'+
    '<div><span class="lbl">Precio del catálogo</span><div class="cat-tipos" role="group" aria-label="Precio del catálogo">'+Object.keys(TIPOS).map(function(k){return '<button class="btn sm" type="button" data-tipo="'+k+'" aria-pressed="'+(k===tipo)+'">'+TIPOS[k].t+'</button>'}).join('')+'</div><p class="small muted" id="cTipoAy" style="margin:4px 0 0"></p></div>'+
    '<div class="form">'+fld('cTit','Título','<input class="inp" id="cTit" maxlength="60" value="'+esc(pr.titulo||'Catálogo de juguetes')+'">')+
      fld('cSub','Subtítulo','<input class="inp" id="cSub" maxlength="40" value="'+esc(sub)+'">','Por ejemplo, el mes o la temporada.')+'</div>'+
    '<div class="pf"><b id="cCuenta"></b><div class="row"><button class="btn sm" type="button" id="cTodos">Marcar todos</button><button class="btn sm" type="button" id="cNinguno">Quitar todos</button></div></div>'+
    '<div class="cat-lista">'+J.map(function(j){return '<label class="cat-it"><input type="checkbox" data-cat="'+esc(j.p.id)+'"'+(quitados[j.p.id]?'':' checked')+'>'+
      (j.foto?'<img src="'+esc(j.foto)+'" alt="" loading="lazy">':'<span class="cat-sf" aria-hidden="true"><i class="bi bi-image"></i></span>')+
      '<span class="cat-tx"><b>'+esc(j.p.nombre)+'</b><small>'+esc([j.cat,j.cond,num(j.disp)+' disp.'].filter(Boolean).join(' · '))+'</small></span><span class="cat-pr" data-pr="'+esc(j.p.id)+'"></span><input class="inp num cat-man" type="number" min="1" step="1" inputmode="numeric" aria-label="Precio de '+esc(j.p.nombre)+'" data-man="'+esc(j.p.id)+'" value="'+esc(manual[j.p.id]||(j.publico>0?j.publico:''))+'" hidden></label>'}).join('')+'</div>'+
    '<p class="small muted" id="cAviso" style="margin:0"></p>'+
    '<div class="pf"><span class="small muted" id="cEstado"></span><div class="row"><button class="btn" type="button" data-close2>Cerrar</button><button class="btn" type="button" id="cShare" hidden><i class="bi bi-share" aria-hidden="true"></i>Compartir</button><button class="btn primary" type="button" id="cGen"><i class="bi bi-file-earmark-pdf" aria-hidden="true"></i>Generar PDF</button></div></div></div>',
  function(el){
    var g=function(s){return el.querySelector(s)},pdf=null;
    el.querySelectorAll('[data-close2]').forEach(function(b){b.addEventListener('click',PC.closeModal)});
    function q(a,id){return el.querySelector('['+a+'="'+(window.CSS&&CSS.escape?CSS.escape(id):id)+'"]')}
    /** Precio de cada juguete según el tipo elegido (manual: lo escrito en su casilla). */
    function precioDe(j){if(tipo==='ninguno')return 0;if(tipo==='interm')return j.interm;if(tipo==='manual'){var v=Math.round(+q('data-man',j.p.id).value||0);return v>0?v:0}return j.publico}
    /** Entra al PDF si tiene el precio elegido, o siempre cuando el catálogo va sin precios. */
    function incluible(j){return tipo==='ninguno'||j.precio>0}
    function elegidos(){return J.filter(function(j){var c=q('data-cat',j.p.id);return c&&c.checked&&!c.disabled}).map(function(j){return Object.assign({},j,{precio:precioDe(j)})})}
    /** Aplica el tipo de precio: muestra el precio o la casilla manual y desactiva los que no tienen ese precio. */
    function aplicarTipo(){el.querySelectorAll('[data-tipo]').forEach(function(b){b.setAttribute('aria-pressed',String(b.dataset.tipo===tipo))});g('#cTipoAy').textContent=TIPOS[tipo].ay;
      J.forEach(function(j){var c=q('data-cat',j.p.id),s=q('data-pr',j.p.id),m=q('data-man',j.p.id),v=tipo==='manual'||tipo==='ninguno'?1:precioDe(j);
        m.hidden=tipo!=='manual';s.hidden=tipo==='manual'||tipo==='ninguno';s.textContent=v>0?money(v):(tipo==='interm'?'Sin mínimo':'Sin precio');
        c.disabled=!(v>0);c.closest('.cat-it').classList.toggle('sinp',!(v>0));if(!(v>0))c.checked=false;else if(!quitados[j.p.id])c.checked=true});cuenta()}
    function cuenta(){var e=elegidos().filter(incluible),sf=e.filter(function(j){return !j.foto}).length,sp=tipo==='ninguno'?0:J.filter(function(j){return !(precioDe(j)>0)}).length,
        sm=tipo==='manual'?J.filter(function(j){var c=q('data-cat',j.p.id);return c.checked&&!(precioDe(j)>0)}).length:0;
      g('#cCuenta').textContent=e.length+' de '+J.length+' juguetes · '+(e.length?Math.ceil(e.length/6)+1:0)+' páginas';
      g('#cAviso').textContent=[sf?sf+' sin foto (aparecen con «Foto próximamente»; agrégala en Editar para que se vean mejor).':'',tipo==='manual'?(sm?sm+(sm>1?' marcados':' marcado')+' sin precio: escríbelo en su casilla o no se incluye'+(sm>1?'n.':'.'):''):sp?sp+(tipo==='interm'?' sin precio intermediario: captura su precio mínimo para incluirlos.':' sin precio: captura su precio objetivo para incluirlos.'):'',(function(){var n=e.filter(function(j){return !j.desc}).length;return n?n+' sin descripción (captura su descripción comercial o características para que se vea).':''})()].filter(Boolean).join(' ');
      g('#cGen').disabled=!e.length;pdf=null;g('#cShare').hidden=true}
    el.querySelectorAll('[data-cat]').forEach(function(c){c.addEventListener('change',function(){if(c.checked)delete quitados[c.dataset.cat];else quitados[c.dataset.cat]=1;cuenta()})});
    el.querySelectorAll('[data-tipo]').forEach(function(b){b.addEventListener('click',function(){tipo=b.dataset.tipo;aplicarTipo()})});
    el.querySelectorAll('[data-man]').forEach(function(m){m.addEventListener('input',function(){var v=Math.round(+m.value||0);if(v>0)manual[m.dataset.man]=v;else delete manual[m.dataset.man];var c=q('data-cat',m.dataset.man);if(v>0&&!c.checked){c.checked=true;delete quitados[m.dataset.man]}cuenta()})});
    g('#cTodos').addEventListener('click',function(){el.querySelectorAll('[data-cat]:not([disabled])').forEach(function(c){c.checked=true;delete quitados[c.dataset.cat]});cuenta()});
    g('#cNinguno').addEventListener('click',function(){el.querySelectorAll('[data-cat]').forEach(function(c){c.checked=false;quitados[c.dataset.cat]=1});cuenta()});
    ['#cTit','#cSub'].forEach(function(s){g(s).addEventListener('input',function(){pdf=null;g('#cShare').hidden=true})});
    aplicarTipo();
    function nombre(){return archivoDe(g('#cTit').value)}
    g('#cGen').addEventListener('click',function(){var e=elegidos().filter(incluible),b=this;if(!e.length){g('#cEstado').textContent='Ningún juguete marcado tiene precio.';return}b.disabled=true;g('#cEstado').textContent='Preparando…';
      guardar({titulo:g('#cTit').value.trim(),tipo:tipo,manual:manual,quitados:Object.keys(quitados)});
      var o={titulo:g('#cTit').value.trim()||'Catálogo de juguetes',subtitulo:g('#cSub').value.trim()};
      ((document.fonts&&document.fonts.ready)||Promise.resolve()).then(function(){return generar(o,e,function(i,t){g('#cEstado').textContent='Página '+i+' de '+t+'…'})})
        .then(function(pags){pdf=armarPdf(pags);var a=document.createElement('a'),u=URL.createObjectURL(pdf);a.href=u;a.download=nombre();document.body.appendChild(a);a.click();a.remove();setTimeout(function(){URL.revokeObjectURL(u)},60000);
          g('#cEstado').textContent='Listo: '+pags.length+' páginas · '+(pdf.size/1048576).toFixed(1)+' MB';
          var f=new File([pdf],nombre(),{type:'application/pdf'});g('#cShare').hidden=!(navigator.canShare&&navigator.canShare({files:[f]}));PC.toast('Catálogo descargado')})
        .catch(function(){g('#cEstado').textContent='No se pudo generar el catálogo.'}).then(function(){b.disabled=false})});
    g('#cShare').addEventListener('click',function(){if(!pdf)return;var f=new File([pdf],nombre(),{type:'application/pdf'});navigator.share({files:[f],title:g('#cTit').value}).catch(function(){})});
  });
}
window.PCCat={abrir:abrir,juguetes:juguetes,generar:generar,armarPdf:armarPdf};
})();
