/* «Videos promocionales»: interfaz del generador de videos (Remotion).
   Todo lo consulta al servidor en cada visita (/api/videos/...): juguetes, fotos, precios y existencias salen de la BD.
   Esta pantalla NO modifica precios ni productos: solo elige qué juguetes entran al video y cómo se ve. */
(function(){
'use strict';
var PC=window.PC,esc=PC.esc,money=PC.money;
var st={estado:null,productos:[],categorias:[],sel:[],resumen:null,pide:0,trabajo:null,timer:null,q:'',cat:'',noAptos:false,
  op:{modalidad:'general',categoria:'',formato:'instagram_reels',orden:'',soloDestacados:false,excluirAgotados:true,limite:'',diasNovedades:30}};
try{var g=JSON.parse(localStorage.getItem('pallet-videos-op')||'null');if(g)Object.assign(st.op,g)}catch(e){}
try{st.sel=JSON.parse(localStorage.getItem('pallet-videos-sel')||'[]')}catch(e){}
function guardarOp(){try{localStorage.setItem('pallet-videos-op',JSON.stringify(st.op));localStorage.setItem('pallet-videos-sel',JSON.stringify(st.sel))}catch(e){}}
function err(e){PC.toast((e&&e.mensaje)||'No se pudo completar la operación.')}
function $(s){return document.querySelector(s)}
function cuerpo(){return document.getElementById('vidBody')}
var ORDENES={manual:'Orden de selección',nombre:'Nombre (A-Z)',precio_asc:'Precio: menor a mayor',precio_desc:'Precio: mayor a menor',recientes:'Más recientes',disponibles:'Más piezas disponibles'};
var ESTADOS={en_cola:'En cola',renderizando:'Generando',listo:'Listo',error:'Error',cancelado:'Cancelado'};
function seg(s){s=+s||0;return s>=60?Math.floor(s/60)+' min '+Math.round(s%60)+' s':Math.round(s)+' s'}
function mb(b){return b?(b/1048576).toFixed(1)+' MB':''}
function fecha(u){try{return new Date(u).toLocaleString('es-MX',{dateStyle:'medium',timeStyle:'short'})}catch(e){return u}}
function opt(v,t,s){return '<option value="'+esc(v)+'"'+(s?' selected':'')+'>'+esc(t)+'</option>'}

/* ---------------- carga ---------------- */
function render(){
  var b=cuerpo();if(!b)return;
  var n=++st.pide;
  if(!st.estado)b.innerHTML='<div class="card"><p class="muted">Consultando juguetes en la base de datos…</p></div>';
  Promise.all([PC.api('GET','videos/estado'),PC.api('GET','videos/productos'),PC.api('GET','videos/historial'),
    st.catId?Promise.resolve(st.catId):PC.api('GET','videos/identidad/catalogo')]).then(function(r){
    if(n!==st.pide)return;
    st.catId=r[3];
    st.estado=r[0];st.productos=r[1].productos;st.categorias=r[1].categorias;st.historial=r[2];
    var ids={};st.productos.forEach(function(p){ids[p.id]=1});st.sel=st.sel.filter(function(id){return ids[id]});
    pintar();revisar();
    if(window.PCVIDANUNCIO)window.PCVIDANUNCIO.montar({productos:st.productos,estado:st.estado});
  },function(e){if(n===st.pide){b.innerHTML='<div class="card"><p>No se pudo consultar el generador.</p><p class="small muted">'+esc(e.mensaje||'')+'</p></div>'}});
}

function pintar(){
  var e=st.estado,c=e.configuracion,o=st.op,b=cuerpo();
  var req=e.requisitos.length?'<div class="callout sun"><b>Falta preparar el generador:</b><ul style="margin:6px 0 0">'+e.requisitos.map(function(r){return '<li>'+esc(r)+'</li>'}).join('')+'</ul></div>':'';
  b.innerHTML=req+
  '<div class="vid-grid">'+
   '<div class="vid-col">'+
    // 1. Modalidad
    '<form class="card" id="vidOp"><h3>1. Tipo de video</h3><div class="form">'+
      PC.fld('vMod','Modalidad','<select class="sel" id="vMod">'+e.modalidades.map(function(m){return opt(m.id,m.nombre,m.id===o.modalidad)}).join('')+'</select>',ayudaModalidad(o.modalidad),true)+
      (o.modalidad==='categoria'?PC.fld('vCat','Categoría','<select class="sel" id="vCat"><option value="">Elige…</option>'+st.categorias.map(function(k){return opt(k.nombre,k.nombre+' ('+k.aptos+' con foto y precio)',k.nombre===o.categoria)}).join('')+'</select>','',true):'')+
      (o.modalidad==='novedades'?PC.fld('vDias','Registrados en los últimos (días)','<input class="inp num" id="vDias" type="number" min="1" max="365" value="'+esc(o.diasNovedades)+'">','Usa la fecha de ingreso del juguete.'):'')+
      PC.fld('vFmt','Formato','<select class="sel" id="vFmt">'+e.formatos.map(function(f){return opt(f.id,f.nombre,f.id===o.formato)}).join('')+'</select>','MP4 · H.264 · 30 FPS · 1080 × 1920 (9:16)')+
      PC.fld('vOrd','Orden','<select class="sel" id="vOrd"><option value="">Automático</option>'+e.ordenes.map(function(k){return opt(k,ORDENES[k]||k,k===o.orden)}).join('')+'</select>')+
      PC.fld('vLim','Máximo de juguetes','<input class="inp num" id="vLim" type="number" min="1" max="'+c.maxProductos+'" placeholder="'+c.maxProductos+'" value="'+esc(o.limite)+'">','Cada juguete dura '+c.segundosPorProducto+' s.')+
      '<div class="f full vid-checks"><label><input type="checkbox" id="vDest"'+(o.soloDestacados?' checked':'')+'> Solo destacados <span class="muted small">(marca la ★ en los juguetes)</span></label>'+
      '<label><input type="checkbox" id="vAgo"'+(o.excluirAgotados?' checked':'')+'> Excluir agotados o sin piezas vendibles</label></div>'+
    '</div></form>'+
    // 4. Generar
    '<div class="card" id="vidGen"><h3>2. Vista previa y exportación</h3><div id="vidResumen" class="small muted">Revisando…</div>'+
      '<div class="row"><button class="btn" type="button" id="vPrev"'+(e.requisitos.length?' disabled':'')+'><i class="bi bi-play-circle" aria-hidden="true"></i>Vista previa</button>'+
      '<button class="btn primary" type="button" id="vGen"'+(e.requisitos.length?' disabled':'')+'><i class="bi bi-film" aria-hidden="true"></i>Generar MP4</button></div>'+
      '<p class="small muted" style="margin:0">La vista previa usa los primeros 4 juguetes a media resolución. El MP4 final queda en el historial.</p>'+
      '<div id="vidTrabajo"></div></div>'+
    // 3. Marca y textos
    formConfig(c)+
    formIdentidad(c.identidad||st.catId.predeterminada)+
   '</div>'+
   '<div class="vid-col">'+
    '<div class="card"><div class="pf"><h3 style="margin:0">Juguetes en la base de datos</h3><span class="small muted">'+st.productos.filter(function(p){return p.apto}).length+' de '+st.productos.length+' listos para video</span></div>'+
     '<p class="small muted" style="margin:0">Nombre, foto y precio vienen del inventario; los precios se cambian en <button class="lnk" type="button" data-go="inventario">Inventario</button>, no aquí. '+(o.modalidad==='seleccion'?'Marca los juguetes que quieres en el video.':'Los marcados en verde entran al video con esta modalidad.')+'</p>'+
     '<div class="row"><input class="inp" id="vQ" type="search" placeholder="Buscar juguete…" value="'+esc(st.q)+'" style="flex:1 1 200px">'+
      '<select class="sel" id="vFCat"><option value="">Todas las categorías</option>'+st.categorias.map(function(k){return opt(k.nombre,k.nombre+' ('+k.total+')',k.nombre===st.cat)}).join('')+'</select>'+
      '<label class="small"><input type="checkbox" id="vNoAptos"'+(st.noAptos?' checked':'')+'> Ver no aptos</label></div>'+
     (o.modalidad==='seleccion'?'<div class="row"><button class="btn sm" type="button" id="vTodos">Seleccionar los visibles</button><button class="btn sm" type="button" id="vNinguno">Quitar selección</button><span class="small muted" id="vCuenta"></span></div><div id="vOrden"></div>':'')+
     '<div class="vid-cat" id="vCatalogo"></div></div>'+
    '<div class="card"><h3>Historial de videos</h3><div id="vidHist"></div></div>'+
   '</div>'+
  '</div>';
  catalogo();historial();ordenSeleccion();enlazar();enlazarIdentidad();
  if(st.trabajo)seguir(st.trabajo);
}

function ayudaModalidad(m){return {
  general:'Todos los juguetes activos y disponibles con foto y precio.',
  categoria:'Juguetes de una categoría.',
  seleccion:'Solo los juguetes que marques, en el orden que los marques.',
  ofertas:'Juguetes con precio de comparación en la BD: promoción vigente o precio de tiendas mayor al tuyo.',
  novedades:'Juguetes registrados recientemente.'}[m]||''}

function formConfig(c){
  var plats=(PC.datos().PLATS||[]);
  return '<form class="card" id="vidCfg"><h3>3. Marca, textos y audio</h3><div class="form">'+
    PC.fld('cNom','Nombre comercial','<input class="inp" id="cNom" maxlength="60" value="'+esc(c.nombreComercial)+'">')+
    PC.fld('cTel','Teléfono','<input class="inp" id="cTel" maxlength="30" value="'+esc(c.telefono)+'">')+
    PC.fld('cWa','WhatsApp','<input class="inp" id="cWa" maxlength="30" value="'+esc(c.whatsApp)+'">')+
    PC.fld('cFb','Facebook','<input class="inp" id="cFb" maxlength="60" placeholder="/MiTienda" value="'+esc(c.facebook)+'">')+
    PC.fld('cIg','Instagram','<input class="inp" id="cIg" maxlength="60" placeholder="@mitienda" value="'+esc(c.instagram)+'">')+
    PC.fld('cTt','TikTok','<input class="inp" id="cTt" maxlength="60" placeholder="@mitienda" value="'+esc(c.tikTok)+'">')+
    '<div class="f full"><label>Logotipo</label><div class="row">'+(c.logo?'<img src="/api/videos/logo?v='+esc(c.logo)+'" alt="Logotipo" class="vid-logo">':'<span class="small muted">Sin logotipo</span>')+
      '<label class="btn sm"><input type="file" id="cLogo" accept="image/png,image/jpeg,image/webp" hidden>'+(c.logo?'Cambiar':'Subir')+'</label>'+(c.logo?'<button class="btn sm" type="button" id="cLogoX">Quitar</button>':'')+'</div><span class="hint">PNG, JPG o WEBP de hasta 2 MB (mejor con fondo transparente).</span></div>'+
    PC.fld('cIntro','Texto de introducción','<input class="inp" id="cIntro" maxlength="60" value="'+esc(c.textoIntro)+'">','',true)+
    PC.fld('cCt','Título del cierre','<input class="inp" id="cCt" maxlength="60" value="'+esc(c.cierreTitulo)+'">','',true)+
    PC.fld('cC1','Cierre, renglón 1','<input class="inp" id="cC1" maxlength="80" value="'+esc(c.cierreLinea1)+'">','',true)+
    PC.fld('cC2','Cierre, renglón 2','<input class="inp" id="cC2" maxlength="80" value="'+esc(c.cierreLinea2)+'">','',true)+
    '<div class="f full vid-checks"><label><input type="checkbox" id="cMus"'+(c.musica?' checked':'')+'> Música</label><label><input type="checkbox" id="cEf"'+(c.efectos?' checked':'')+'> Efectos de sonido</label>'+
      '<label><input type="checkbox" id="cTien"'+(c.mostrarPrecioTiendas?' checked':'')+'> Mostrar el precio de tiendas tachado (cuando es mayor)</label></div>'+
    PC.fld('cVol','Volumen de la música','<input class="inp" id="cVol" type="range" min="0" max="1" step="0.05" value="'+esc(c.volumenMusica)+'">')+
    '<div class="f"><label>Pista de música</label><div class="row"><span class="small">'+(c.musicaArchivo?'Propia: '+esc(c.musicaArchivo):'Incluida (generada, libre de derechos)')+'</span>'+
      '<label class="btn sm"><input type="file" id="cMusF" accept=".mp3,.wav,.m4a,.ogg" hidden>Usar otra…</label>'+(c.musicaArchivo?'<button class="btn sm" type="button" id="cMusX">Usar la incluida</button>':'')+'</div>'+
      '<span class="hint">Solo música con licencia para uso comercial.</span></div>'+
    PC.fld('cSeg','Segundos por juguete','<input class="inp num" id="cSeg" type="number" min="2" max="8" step="0.5" value="'+esc(c.segundosPorProducto)+'">')+
    PC.fld('cMax','Máximo de juguetes por video','<input class="inp num" id="cMax" type="number" min="1" max="60" value="'+esc(c.maxProductos)+'">')+
    PC.fld('cPlat','Precio promocional de','<select class="sel" id="cPlat"><option value="">No usar</option>'+plats.map(function(p){return opt(p.codigo,p.nombre,p.codigo===c.plataformaPrecios)}).join('')+'</select>','Usa el precio promocional vigente calculado en Análisis › Simulador para esa plataforma.')+
  '</div><div class="row"><button class="btn primary" type="submit"><i class="bi bi-check2" aria-hidden="true"></i>Guardar</button></div></form>';
}

/* ---------------- identidad visual de los anuncios ---------------- */
var COLORES_ID=[['fondo','Fondo'],['primario','Principal'],['secundario','Secundario'],['acento','Acento (precio, botón)'],['texto','Texto']];
function formIdentidad(i){
  var k=st.catId,c=i.colores,tieneLogo=!!(st.estado.configuracion.logo);
  var tip=k.tipografias.filter(function(t){return t.id===i.tipografia})[0]||k.tipografias[0];
  var cie=k.estilosCierre.filter(function(t){return t.id===i.estiloCierre})[0]||k.estilosCierre[0];
  return '<form class="card" id="vidId"><h3>4. Identidad visual de los anuncios</h3>'+
    '<p class="small muted" style="margin:0">Colores, letra, cierre y llamado a la acción de los anuncios por storyboard. El nombre, el logotipo y los contactos se toman de la sección 3. El video carrusel conserva su diseño.</p>'+
    '<div class="f full"><label>Paletas de partida</label><div class="vid-paletas">'+k.paletas.map(function(p){
      return '<button type="button" class="vid-paleta" data-paleta="'+esc(p.id)+'" title="'+esc(p.nombre)+'">'+
        ['fondo','primario','secundario','acento','texto'].map(function(x){return '<i style="background:'+esc(p[x])+'"></i>'}).join('')+'<span>'+esc(p.nombre)+'</span></button>'}).join('')+
    '</div><span class="hint">Aplica los 5 colores; después puedes ajustar cada uno.</span></div>'+
    '<div class="vid-colores">'+COLORES_ID.map(function(x){return '<label class="vid-color"><input type="color" id="iC_'+x[0]+'" value="'+esc(c[x[0]])+'"><span>'+esc(x[1])+'</span></label>'}).join('')+'</div>'+
    '<div class="vid-id-grid"><div><div id="iMuestra">'+muestraIdentidad(i)+'</div><span class="hint">Muestra con datos de ejemplo; la letra elegida se ve en el video.</span></div><div id="iRevision" class="small"></div></div>'+
    '<div class="form">'+
    PC.fld('iTip','Tipografía','<select class="sel" id="iTip">'+k.tipografias.map(function(t){return opt(t.id,t.nombre,t.id===i.tipografia)}).join('')+'</select>','<span id="iTipH">'+esc(tip.finalidad)+' ('+esc(tip.llamativa)+(tip.lectura!==tip.llamativa?' + '+esc(tip.lectura):'')+')</span>',true)+
    PC.fld('iCie','Estilo de cierre','<select class="sel" id="iCie">'+k.estilosCierre.map(function(t){return opt(t.id,t.nombre,t.id===i.estiloCierre)}).join('')+'</select>','<span id="iCieH">'+esc(cie.finalidad)+'</span>',true)+
    '<div class="f full vid-checks"><label><input type="checkbox" id="iLogo"'+(i.logoEnEscenas?' checked':'')+(tieneLogo?'':' disabled')+'> Mostrar el logotipo pequeño en la esquina de las escenas'+(tieneLogo?'':' <span class="muted small">(sube un logotipo en la sección 3)</span>')+'</label></div>'+
    PC.fld('iWa','Llamado por WhatsApp','<input class="inp" id="iWa" maxlength="'+k.maxTextoCta+'" value="'+esc(i.ctaWhatsApp)+'">')+
    PC.fld('iTel','Llamado por teléfono','<input class="inp" id="iTel" maxlength="'+k.maxTextoCta+'" value="'+esc(i.ctaTelefono)+'">')+
    PC.fld('iMsg','Llamado por mensaje','<input class="inp" id="iMsg" maxlength="'+k.maxTextoCta+'" value="'+esc(i.ctaMensaje)+'">','Cuando no hay WhatsApp ni teléfono configurados.')+
    PC.fld('iSec','Segundo renglón del llamado (opcional)','<input class="inp" id="iSec" maxlength="'+k.maxTextoCtaSecundario+'" value="'+esc(i.ctaSecundario)+'">','Sin precios, números, descuentos, envíos ni existencias: lo que se anuncia debe poder respaldarse.',true)+
    '</div><div class="row"><button class="btn primary" type="submit"><i class="bi bi-check2" aria-hidden="true"></i>Guardar identidad</button>'+
    '<button class="btn" type="button" id="iRest">Restaurar la original</button></div></form>';
}
/* Muestra aproximada con los colores elegidos (letra genérica: la tipografía elegida se ve en el video). */
function muestraIdentidad(i){
  var c=i.colores,tinta=contrasteTinta(c.acento),nom=st.estado.configuracion.nombreComercial||'Tu negocio';
  return '<div class="vid-muestra" style="background:radial-gradient(circle at 50% 30%,'+esc(c.primario)+','+esc(c.fondo)+' 70%);color:'+esc(c.texto)+'">'+
    '<b style="font-size:1.25rem;line-height:1.1">¡Mira esto!</b><b style="color:'+esc(c.acento)+';font-size:1.1rem">Nombre del juguete</b>'+
    '<span class="vid-m-precio" style="background:'+esc(c.acento)+';color:'+tinta+'">$999</span>'+
    '<span class="vid-m-panel" style="background:'+esc(c.primario)+';border-color:'+esc(c.acento)+'">'+esc(nom)+'</span>'+
    '<span class="vid-m-boton" style="background:'+esc(c.acento)+';color:'+tinta+'">'+esc(i.ctaWhatsApp||'Escríbenos')+'</span>'+
    '<i class="vid-m-sec" style="background:'+esc(c.secundario)+'"></i></div>';
}
function contrasteTinta(hex){var n=parseInt(String(hex).slice(1,7),16)||0;return (0.299*(n>>16&255)+0.587*(n>>8&255)+0.114*(n&255))>150?'#111111':'#FFFFFF'}
function leerIdentidad(){var v=function(id){return document.getElementById(id).value},col={};
  COLORES_ID.forEach(function(x){col[x[0]]=v('iC_'+x[0]).toUpperCase()});
  return {colores:col,tipografia:v('iTip'),estiloCierre:v('iCie'),logoEnEscenas:$('#iLogo').checked,
    ctaWhatsApp:v('iWa'),ctaTelefono:v('iTel'),ctaMensaje:v('iMsg'),ctaSecundario:v('iSec')}}
function pintarRevision(r){var el=$('#iRevision');if(!el)return;
  var e=(r.errores||[]),a=(r.avisos||[]);
  el.innerHTML=(e.length?'<div class="callout bad"><b>Por corregir</b><ul>'+e.map(function(x){return '<li>'+esc(x.mensaje)+'</li>'}).join('')+'</ul></div>':'')+
    (a.length?'<div class="callout sun"><b>Recomendaciones</b><ul>'+a.map(function(x){return '<li>'+esc(x.mensaje)+'</li>'}).join('')+'</ul></div>':'')+
    (!e.length&&!a.length?'<p class="muted"><i class="bi bi-check2-circle" aria-hidden="true"></i> Contraste y textos correctos.</p>':'')}
var tId=0;
function enlazarIdentidad(){
  var f=$('#vidId');if(!f)return;var k=st.catId;
  function revisarId(){var i=leerIdentidad();$('#iMuestra').innerHTML=muestraIdentidad(i);
    var t=k.tipografias.filter(function(x){return x.id===i.tipografia})[0],c=k.estilosCierre.filter(function(x){return x.id===i.estiloCierre})[0];
    if(t)$('#iTipH').textContent=t.finalidad+' ('+t.llamativa+(t.lectura!==t.llamativa?' + '+t.lectura:'')+')';if(c)$('#iCieH').textContent=c.finalidad;
    clearTimeout(tId);tId=setTimeout(function(){PC.api('POST','videos/identidad/validar',i).then(pintarRevision,function(){})},250)}
  f.addEventListener('input',revisarId);f.addEventListener('change',revisarId);
  f.addEventListener('click',function(e){var b=e.target.closest('[data-paleta]');if(!b)return;
    var p=k.paletas.filter(function(x){return x.id===b.dataset.paleta})[0];if(!p)return;
    COLORES_ID.forEach(function(x){document.getElementById('iC_'+x[0]).value=p[x[0]].toLowerCase()});revisarId()});
  $('#iRest').addEventListener('click',function(){if(!confirm('¿Restaurar colores, letra, cierre y textos del llamado originales?'))return;
    guardarIdentidad(k.predeterminada)});
  f.addEventListener('submit',function(e){e.preventDefault();guardarIdentidad(leerIdentidad())});
  revisarId();
}
function guardarIdentidad(i){
  PC.api('PUT','videos/identidad',i).then(function(r){st.estado.configuracion.identidad=r.identidad;
    PC.toast(r.avisos&&r.avisos.length?'Identidad guardada (revisa las recomendaciones)':'Identidad guardada');pintar()},
    function(e){if(e&&e.errores)pintarRevision(e);err(e)})}

/* ---------------- catálogo ---------------- */
function visibles(){
  var q=st.q.trim().toLowerCase();
  return st.productos.filter(function(p){
    if(!st.noAptos&&!p.apto)return false;
    if(st.cat&&p.categoria!==st.cat)return false;
    return !q||p.nombre.toLowerCase().indexOf(q)>=0||(p.codigo||'').toLowerCase().indexOf(q)>=0;
  });
}
function catalogo(){
  var el=document.getElementById('vCatalogo');if(!el)return;
  var enVideo={};(st.resumen&&st.resumen.productos||[]).forEach(function(p){enVideo[p.id]=1});
  var esSel=st.op.modalidad==='seleccion',lista=visibles();
  el.innerHTML=lista.length?lista.map(function(p){
    var marcado=st.sel.indexOf(p.id)>=0,dentro=esSel?marcado:enVideo[p.id];
    return '<article class="vid-prod'+(p.apto?'':' no-apto')+(dentro?' dentro':'')+'" data-id="'+esc(p.id)+'">'+
      '<div class="vid-foto">'+(p.foto?'<img loading="lazy" src="'+esc(p.foto)+'" alt="">':'<span class="small muted">Sin foto</span>')+
        '<button type="button" class="vid-star'+(p.destacado?' on':'')+'" data-star="'+esc(p.id)+'" aria-pressed="'+p.destacado+'" title="Destacado">★</button>'+
        (esSel&&p.apto?'<label class="vid-check"><input type="checkbox" data-sel="'+esc(p.id)+'"'+(marcado?' checked':'')+' aria-label="Incluir en el video"></label>':'')+'</div>'+
      '<div class="vid-info"><div class="vid-nom" title="'+esc(p.nombre)+'">'+esc(p.nombre)+'</div>'+
        '<div><b>'+money(p.precioAnunciado)+'</b> <span class="small muted">MXN</span>'+(p.precioTiendas?' <s class="small muted" title="Precio en tiendas">'+money(p.precioTiendas)+'</s>':'')+'</div>'+
        '<div class="small muted">'+p.disponibles+' disp. · '+esc(p.categoria)+'</div>'+
        (p.motivos.length?'<div>'+p.motivos.map(function(m){return '<span class="pill cancelado">'+esc(m)+'</span>'}).join(' ')+'</div>':'')+
      '</div></article>';
  }).join(''):'<p class="muted">No hay juguetes con estos filtros.</p>';
  var cu=document.getElementById('vCuenta');if(cu)cu.textContent=st.sel.length+' seleccionado'+(st.sel.length===1?'':'s');
}
function ordenSeleccion(){
  var el=document.getElementById('vOrden');if(!el)return;
  var porId={};st.productos.forEach(function(p){porId[p.id]=p});
  el.innerHTML=st.sel.length?'<details open><summary class="small">Orden en el video ('+st.sel.length+')</summary><ol class="vid-orden">'+st.sel.map(function(id,i){var p=porId[id];
    return '<li><span>'+esc(p?p.nombre:id)+'</span><span class="row"><button class="btn sm" type="button" data-sube="'+i+'" aria-label="Subir"'+(i?'':' disabled')+'>↑</button><button class="btn sm" type="button" data-baja="'+i+'" aria-label="Bajar"'+(i<st.sel.length-1?'':' disabled')+'>↓</button><button class="btn sm" type="button" data-quita="'+i+'" aria-label="Quitar">✕</button></span></li>'}).join('')+'</ol></details>':'';
}

/* ---------------- selección en el servidor ---------------- */
function solicitud(){
  var o=st.op;
  return {modalidad:o.modalidad,categoria:o.categoria||null,ids:o.modalidad==='seleccion'?st.sel:null,soloDestacados:o.soloDestacados,
    excluirAgotados:o.excluirAgotados,orden:o.orden||null,limite:o.limite?+o.limite:null,diasNovedades:o.diasNovedades?+o.diasNovedades:null};
}
var tRev=null;
function revisar(){clearTimeout(tRev);tRev=setTimeout(function(){
  var el=document.getElementById('vidResumen');if(!el)return;
  if(st.op.modalidad==='seleccion'&&!st.sel.length){st.resumen=null;el.innerHTML='Marca los juguetes que quieres en el video.';catalogo();return}
  if(st.op.modalidad==='categoria'&&!st.op.categoria){st.resumen=null;el.innerHTML='Elige una categoría.';catalogo();return}
  PC.api('POST','videos/seleccion',solicitud()).then(function(r){
    st.resumen=r;
    el.innerHTML='<b>'+r.productos.length+' juguete'+(r.productos.length===1?'':'s')+'</b> · duración aproximada <b>'+seg(r.duracionSeg)+'</b>'+
      (r.descartados.length?' · '+r.descartados.length+' no entran (sin foto, sin precio, retirados o agotados)':'')+
      (r.avisos.length?'<div class="callout sun" style="margin-top:6px">'+r.avisos.map(esc).join('<br>')+'</div>':'');
    catalogo();
  },function(e){st.resumen=null;el.innerHTML='<span style="color:var(--bad)">'+esc(e.mensaje)+'</span>';catalogo()});
},250)}

/* ---------------- generar y seguir ---------------- */
function generar(previa){
  if(st.op.modalidad==='seleccion'&&!st.sel.length){PC.toast('Marca al menos un juguete');return}
  PC.api('POST','videos/generar',{seleccion:solicitud(),formato:st.op.formato,vistaPrevia:previa}).then(function(r){
    st.trabajo=r.id;seguir(r.id);if(!previa)cargarHistorial();
  },err);
}
function seguir(id){
  clearTimeout(st.timer);
  PC.api('GET','videos/trabajos/'+id).then(function(t){
    var el=document.getElementById('vidTrabajo');if(!el)return;
    var pct=Math.round((+t.progreso||0)*100);
    if(t.estado==='listo'){
      var url='/api/videos/trabajos/'+encodeURIComponent(t.id)+'/archivo';
      el.innerHTML='<div class="vid-listo"><video src="'+url+'" controls playsinline class="vid-player"></video>'+
        '<div class="row"><a class="btn primary" href="'+url+'?descargar=true" download><i class="bi bi-download" aria-hidden="true"></i>Descargar MP4</a>'+
        '<span class="small muted">'+(t.vistaPrevia?'Vista previa (media resolución, no se guarda en el historial)':'Guardado en el historial')+' · '+seg(t.duracionSeg)+' · '+mb(t.bytes)+'</span>'+verificado(t)+'</div></div>';
      st.trabajo=null;cargarHistorial();return;
    }
    if(t.estado==='error'||t.estado==='cancelado'){el.innerHTML='<div class="callout sun"><b>'+(t.estado==='error'?'No se pudo generar el video.':'Cancelado.')+'</b> '+esc(t.error||'')+'</div>';st.trabajo=null;cargarHistorial();return}
    el.innerHTML='<div class="vid-prog"><div class="small"><b>'+esc(ESTADOS[t.estado]||t.estado)+'</b> · '+esc(t.etapa||'')+' · '+pct+' %</div>'+
      '<div class="vid-barra" role="progressbar" aria-valuenow="'+pct+'" aria-valuemin="0" aria-valuemax="100"><i style="width:'+pct+'%"></i></div>'+
      '<button class="btn sm" type="button" data-cancelar="'+esc(t.id)+'">Cancelar</button></div>';
    st.timer=setTimeout(function(){seguir(id)},1500);
  },function(e){err(e);st.trabajo=null});
}

/* ---------------- calidad (Fase 7) ---------------- */
var ICONO_CALIDAD={ok:'bi-check-circle-fill',aviso:'bi-exclamation-triangle-fill',error:'bi-x-octagon-fill'};
/* Lista de revisiones de calidad: resumen (qué se garantiza) y problemas (qué falta).
   extra[id] = {nivel, problemas[]} agrega lo medido en el navegador (legibilidad de cada texto). */
function calidadHtml(revs,extra){
  if(!revs||!revs.length)return '';
  var orden={ok:0,aviso:1,error:2};
  return '<ul class="vid-calidad">'+revs.map(function(r){var x=extra&&extra[r.id],probs=(r.problemas||[]).concat(x?x.problemas:[]);
    var est=x&&orden[x.nivel]>orden[r.estado]?x.nivel:r.estado;
    return '<li class="'+esc(est)+'"><i class="bi '+(ICONO_CALIDAD[est]||'bi-circle')+'" aria-hidden="true"></i><div><b>'+esc(r.nombre)+'</b>'+
      '<span class="small muted"> '+esc(r.resumen)+'</span>'+(probs.length?'<ul class="small">'+probs.map(function(y){return '<li>'+esc(y)+'</li>'}).join('')+'</ul>':'')+'</div></li>'}).join('')+'</ul>';
}
/* Marca corta del archivo verificado (historial y resultado). */
function verificado(v){var a=(v.calidad||[]).filter(function(r){return r.id==='archivo'})[0];if(!a)return '';
  return ' <span class="vid-verif '+esc(a.estado)+'" title="'+esc(a.resumen+' '+(a.problemas||[]).join(' '))+'"><i class="bi '+(ICONO_CALIDAD[a.estado]||'')+'" aria-hidden="true"></i> '+(a.estado==='ok'?'Verificado':'Revisar')+'</span>'}

/* ---------------- historial ---------------- */
function cargarHistorial(){PC.api('GET','videos/historial').then(function(h){st.historial=h;historial()},function(){})}
function historial(){
  var el=document.getElementById('vidHist');if(!el)return;
  var h=st.historial||[];
  el.innerHTML=h.length?'<div class="vid-tw"><table class="dtab"><thead><tr><th>Fecha</th><th>Video</th><th>Juguetes</th><th>Estado</th><th></th></tr></thead><tbody>'+h.map(function(v){
    var url='/api/videos/trabajos/'+encodeURIComponent(v.id)+'/archivo';
    return '<tr><td class="small">'+esc(fecha(v.creadoUtc))+'</td><td>'+esc(v.modalidadNombre)+(v.categoria?' · '+esc(v.categoria):'')+(v.titulo?' · '+esc(v.titulo):'')+'<div class="small muted">'+esc(v.formatoNombre)+' · '+seg(v.duracionSeg)+(v.bytes?' · '+mb(v.bytes):'')+'</div></td>'+
      '<td><details><summary class="small">'+v.totalProductos+'</summary><ul class="small" style="margin:4px 0;padding-left:16px">'+v.productos.map(function(p){return '<li>'+esc(p.nombre)+' — '+money(p.precio)+'</li>'}).join('')+'</ul></details></td>'+
      '<td><span class="pill '+(v.estado==='listo'?'entregado':v.estado==='error'?'cancelado':'apartado')+'">'+esc(ESTADOS[v.estado]||v.estado)+'</span>'+verificado(v)+(v.error?'<div class="small muted">'+esc(v.error)+'</div>':'')+'</td>'+
      '<td class="row">'+(v.estado==='listo'&&v.existe?'<a class="btn sm" href="'+url+'" target="_blank" rel="noopener">Ver</a><a class="btn sm" href="'+url+'?descargar=true" download>Descargar</a>':'')+
      '<button class="btn sm danger" type="button" data-borrar="'+esc(v.id)+'" aria-label="Borrar">✕</button></td></tr>'}).join('')+'</tbody></table></div>':'<p class="muted small">Aún no hay videos generados.</p>';
}

/* ---------------- eventos ---------------- */
function enlazar(){
  var b=cuerpo();
  function cambio(){var o=st.op,v=function(id){var x=document.getElementById(id);return x?x.value:undefined};
    var m=v('vMod'),volver=m!==o.modalidad;o.modalidad=m;
    if(v('vCat')!==undefined)o.categoria=v('vCat');if(v('vDias')!==undefined)o.diasNovedades=v('vDias');
    o.formato=v('vFmt');o.orden=v('vOrd');o.limite=v('vLim');o.soloDestacados=$('#vDest').checked;o.excluirAgotados=$('#vAgo').checked;
    guardarOp();if(volver)pintar();revisar()}
  $('#vidOp').addEventListener('change',cambio);
  $('#vidOp').addEventListener('submit',function(e){e.preventDefault()});
  $('#vPrev').addEventListener('click',function(){generar(true)});
  $('#vGen').addEventListener('click',function(){generar(false)});
  $('#vQ').addEventListener('input',function(e){st.q=e.target.value;catalogo()});
  $('#vFCat').addEventListener('change',function(e){st.cat=e.target.value;catalogo()});
  $('#vNoAptos').addEventListener('change',function(e){st.noAptos=e.target.checked;catalogo()});
  if($('#vTodos'))$('#vTodos').addEventListener('click',function(){visibles().forEach(function(p){if(p.apto&&st.sel.indexOf(p.id)<0)st.sel.push(p.id)});guardarOp();catalogo();ordenSeleccion();revisar()});
  if($('#vNinguno'))$('#vNinguno').addEventListener('click',function(){st.sel=[];guardarOp();catalogo();ordenSeleccion();revisar()});
  b.addEventListener('click',function(e){
    var t=e.target.closest('[data-star],[data-sube],[data-baja],[data-quita],[data-cancelar],[data-borrar],[data-go]');if(!t)return;
    if(t.dataset.go){PC.go(t.dataset.go);return}
    if(t.dataset.star){var id=t.dataset.star,p=st.productos.filter(function(x){return x.id===id})[0];
      PC.api('PUT','videos/destacados/'+encodeURIComponent(id)+'?destacado='+(!p.destacado),{}).then(function(){p.destacado=!p.destacado;catalogo();revisar()},err);return}
    if(t.dataset.cancelar){PC.api('POST','videos/trabajos/'+t.dataset.cancelar+'/cancelar',{}).then(null,err);return}
    if(t.dataset.borrar){if(!confirm('¿Borrar este video del historial y su archivo MP4?'))return;
      PC.api('DELETE','videos/historial/'+t.dataset.borrar).then(cargarHistorial,err);return}
    var i,s=st.sel;
    if(t.dataset.sube!==undefined){i=+t.dataset.sube;s.splice(i-1,0,s.splice(i,1)[0])}
    else if(t.dataset.baja!==undefined){i=+t.dataset.baja;s.splice(i+1,0,s.splice(i,1)[0])}
    else if(t.dataset.quita!==undefined){s.splice(+t.dataset.quita,1)}
    guardarOp();ordenSeleccion();catalogo();revisar();
  });
  b.addEventListener('change',function(e){var t=e.target;
    if(t.dataset&&t.dataset.sel){var id=t.dataset.sel,i=st.sel.indexOf(id);if(t.checked&&i<0)st.sel.push(id);if(!t.checked&&i>=0)st.sel.splice(i,1);guardarOp();ordenSeleccion();catalogo();revisar()}
  });
  $('#vidCfg').addEventListener('submit',function(e){e.preventDefault();var v=function(id){return document.getElementById(id).value};
    PC.api('PUT','videos/configuracion',{nombreComercial:v('cNom'),telefono:v('cTel'),whatsApp:v('cWa'),facebook:v('cFb'),instagram:v('cIg'),tikTok:v('cTt'),
      textoIntro:v('cIntro'),cierreTitulo:v('cCt'),cierreLinea1:v('cC1'),cierreLinea2:v('cC2'),musica:$('#cMus').checked,volumenMusica:+v('cVol'),efectos:$('#cEf').checked,
      mostrarPrecioTiendas:$('#cTien').checked,plataformaPrecios:v('cPlat'),segundosPorProducto:+v('cSeg'),maxProductos:+v('cMax')})
      .then(function(c){st.estado.configuracion=c;PC.toast('Configuración guardada');render()},err)});
  function subir(url,input,extra){var f=input.files[0];if(!f)return;var fd=new FormData();fd.append('archivo',f);if(extra)Object.keys(extra).forEach(function(k){fd.append(k,extra[k])});
    fetch('/api/'+url,{method:'POST',body:fd}).then(function(r){return r.json().catch(function(){return {}}).then(function(j){if(!r.ok)throw {mensaje:j.mensaje||'No se pudo subir'};PC.toast('Archivo guardado');render()})}).catch(err)}
  $('#cLogo').addEventListener('change',function(e){subir('videos/logo',e.target)});
  if($('#cLogoX'))$('#cLogoX').addEventListener('click',function(){PC.api('DELETE','videos/logo').then(render,err)});
  $('#cMusF').addEventListener('change',function(e){if(!confirm('¿Confirmas que tienes licencia para usar esta música con fines comerciales?')){e.target.value='';return}subir('videos/musica',e.target,{licencia:'si'})});
  if($('#cMusX'))$('#cMusX').addEventListener('click',function(){PC.api('DELETE','videos/musica').then(render,err)});
}

/* ---------------- pestañas: carrusel / anuncio publicitario ---------------- */
var pestana='carrusel';try{pestana=localStorage.getItem('pallet-videos-pestana')||'carrusel'}catch(e){}
function mostrarPestana(p){pestana=p;try{localStorage.setItem('pallet-videos-pestana',p)}catch(e){}
  document.querySelectorAll('[data-vsub]').forEach(function(b){if(b.dataset.vsub===p)b.setAttribute('aria-current','page');else b.removeAttribute('aria-current')});
  var c=document.getElementById('vidBody'),a=document.getElementById('vidAnuncio');if(c)c.hidden=p!=='carrusel';if(a)a.hidden=p!=='anuncio';
  if(window.PCVIDANUNCIO){if(p==='anuncio')window.PCVIDANUNCIO.reanudar();else window.PCVIDANUNCIO.detener()}}
document.addEventListener('click',function(e){var b=e.target.closest('[data-vsub]');if(b)mostrarPestana(b.dataset.vsub)});
mostrarPestana(pestana);

window.PCVID={render:render,calidadHtml:calidadHtml,verificado:verificado,recargarHistorial:function(){cargarHistorial()},salir:function(){if(window.PCVIDANUNCIO)window.PCVIDANUNCIO.detener()}};
})();
