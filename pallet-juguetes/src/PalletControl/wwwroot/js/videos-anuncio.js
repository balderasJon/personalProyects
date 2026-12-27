/* «Videos promocionales › Anuncio publicitario»: propuestas del motor creativo, editor del storyboard y vista previa
   en el navegador con el reproductor de Remotion (la misma composición que el MP4, sin renderizar).
   Cada cambio se valida en el servidor (/api/videos/anuncios/vista), que agrega precio, fotos e identidad desde la BD.
   El borrador se guarda en este navegador (localStorage); no modifica productos ni precios. */
(function(){
'use strict';
var PC=window.PC,esc=PC.esc;
var CLAVE='pallet-videos-anuncio';
var A={ctx:null,cat:null,motor:null,ids:[],perfil:'explosivo',duracion:15,formato:'instagram_reels',propuestas:null,fuente:null,avisosProp:[],
  sb:null,props:null,valido:true,errores:[],avisos:[],calidad:null,textos:null,trabajo:null,timer:0,rep:null,abierta:0,tVista:0,pide:0,ocupado:false,cargado:false};
try{var g=JSON.parse(localStorage.getItem(CLAVE)||'null');if(g){A.ids=g.ids||[];A.perfil=g.perfil||A.perfil;A.duracion=g.duracion||A.duracion;A.formato=g.formato||A.formato;A.sb=g.sb||null}}catch(e){}
function guardar(){try{localStorage.setItem(CLAVE,JSON.stringify({ids:A.ids,perfil:A.perfil,duracion:A.duracion,formato:A.formato,sb:A.sb}))}catch(e){}}
function $(s){return document.querySelector(s)}
function raiz(){return document.getElementById('vidAnuncio')}
function err(e){PC.toast((e&&e.mensaje)||'No se pudo completar la operación.')}
function opt(v,t,s,tit){return '<option value="'+esc(v)+'"'+(s?' selected':'')+(tit?' title="'+esc(tit)+'"':'')+'>'+esc(t)+'</option>'}
function porId(lista,id){for(var i=0;i<lista.length;i++)if(lista[i].id===id)return lista[i];return null}
function copia(o){return JSON.parse(JSON.stringify(o))}
function producto(id){return porId(A.ctx.productos,id)}
var NOMBRE_FUENTE={claude:'Claude',reglas:'Reglas',mixta:'Claude + reglas'};

/* ---------------- entrada desde videos.js ---------------- */
function montar(ctx){
  A.ctx=ctx;
  A.ids=A.ids.filter(function(id){var p=producto(id);return p&&p.apto});
  if(A.cargado){pintarConfig();return}
  var el=raiz();if(!el)return;
  el.innerHTML='<div class="card"><p class="muted">Cargando el motor creativo…</p></div>';
  Promise.all([PC.api('GET','videos/storyboard/catalogo'),PC.api('GET','videos/creativo/estado')]).then(function(r){
    A.cat=r[0];A.motor=r[1];A.cargado=true;pintar();if(A.sb)vista(true);
  },function(e){el.innerHTML='<div class="card"><p>No se pudo cargar el motor creativo.</p><p class="small muted">'+esc(e.mensaje||'')+'</p></div>'});
}

/* ---------------- estructura ---------------- */
function pintar(){
  var el=raiz();if(!el)return;
  destruirReproductor();
  el.innerHTML='<div id="anConfig"></div><div id="anPropuestas"></div><div id="anEditor"></div>';
  pintarConfig();pintarPropuestas();pintarEditor();
}

function pintarConfig(){
  var el=$('#anConfig');if(!el)return;
  var aptos=A.ctx.productos.filter(function(p){return p.apto});
  var tipo=A.ids.length>1?'Carrusel de '+A.ids.length+' juguetes':'Un juguete';
  el.innerHTML='<form class="card" id="anCfg"><div class="pf"><h3 style="margin:0">1. Qué anunciar</h3>'+
    '<span class="small '+(A.motor.claude?'':'muted')+'"><i class="bi '+(A.motor.claude?'bi-stars':'bi-gear')+'" aria-hidden="true"></i> '+esc(A.motor.claude?'Propuestas con Claude':'Propuestas por reglas')+'</span></div>'+
    '<p class="small muted" style="margin:0">'+esc(A.motor.mensaje)+'</p>'+
    '<div class="form">'+
    '<div class="f full"><label for="anBusca">Juguetes (1 a 5)</label><div class="row"><input class="inp" id="anBusca" list="anLista" placeholder="Escribe para buscar un juguete apto…" style="flex:1 1 240px"'+(A.ids.length>=5?' disabled':'')+'>'+
      '<datalist id="anLista">'+aptos.filter(function(p){return A.ids.indexOf(p.id)<0}).map(function(p){return '<option value="'+esc(p.nombre+' · '+p.codigo)+'">'}).join('')+'</datalist></div>'+
      '<div class="an-chips">'+(A.ids.length?A.ids.map(function(id){var p=producto(id);return '<span class="an-chip">'+(p.foto?'<img src="'+esc(p.foto)+'" alt="">':'')+esc(p.nombre)+' <button type="button" class="lnk" data-quitar="'+esc(id)+'" aria-label="Quitar '+esc(p.nombre)+'">×</button></span>'}).join(''):'<span class="small muted">Ningún juguete elegido. Solo aparecen los que tienen foto, precio y piezas vendibles.</span>')+'</div>'+
      '<span class="hint">'+esc(tipo)+'. Precio y fotos se toman de la base de datos.</span></div>'+
    '<div class="f full"><label>Perfil creativo</label><div class="an-perfiles">'+A.cat.perfiles.map(function(p){
      return '<label class="an-perfil'+(p.id===A.perfil?' on':'')+'"><input type="radio" name="anPerfil" value="'+esc(p.id)+'"'+(p.id===A.perfil?' checked':'')+'><b>'+esc(p.nombre)+'</b><span>'+esc(p.descripcion)+'</span></label>'}).join('')+'</div></div>'+
    PC.fld('anDur','Duración aproximada (segundos)','<input class="inp num" id="anDur" type="number" min="'+A.cat.duracionMinTotal+'" max="'+A.cat.duracionMaxTotal+'" step="1" value="'+esc(A.duracion)+'">','Reels y TikTok: de 10 a 20 s funciona bien.')+
    PC.fld('anFmt','Formato','<select class="sel" id="anFmt">'+A.ctx.estado.formatos.map(function(f){return opt(f.id,f.nombre,f.id===A.formato)}).join('')+'</select>','Define las zonas seguras de cada app (1080 × 1920).')+
    '</div><div class="row"><button class="btn primary" type="submit"'+(A.ids.length&&!A.ocupado?'':' disabled')+'><i class="bi bi-magic" aria-hidden="true"></i>'+(A.ocupado?'Generando…':'Generar 3 propuestas')+'</button>'+
    (A.sb?'<button class="btn" type="button" id="anNuevo">Descartar el anuncio en edición</button>':'')+'</div></form>';
  var f=$('#anCfg');
  f.addEventListener('submit',function(e){e.preventDefault();proponer()});
  $('#anBusca').addEventListener('change',function(e){var v=e.target.value,p=aptos.filter(function(x){return x.nombre+' · '+x.codigo===v})[0];
    if(p&&A.ids.indexOf(p.id)<0&&A.ids.length<5){A.ids.push(p.id);guardar();pintarConfig();var b=$('#anBusca');if(b)b.focus()}});
  f.addEventListener('click',function(e){var q=e.target.closest('[data-quitar]');if(q){A.ids.splice(A.ids.indexOf(q.dataset.quitar),1);guardar();pintarConfig()}});
  f.addEventListener('change',function(e){if(e.target.name==='anPerfil'){A.perfil=e.target.value;guardar();pintarConfig()}if(e.target.id==='anDur'){A.duracion=+e.target.value||15;guardar()}if(e.target.id==='anFmt'){A.formato=e.target.value;guardar();if(A.sb)vista(true)}});
  var n=$('#anNuevo');if(n)n.addEventListener('click',function(){if(!confirm('¿Descartar el anuncio que estás editando?'))return;A.sb=null;A.props=null;guardar();pintar()});
}

/* ---------------- propuestas ---------------- */
function proponer(){
  if(!A.ids.length)return;A.ocupado=true;pintarConfig();
  PC.api('POST','videos/creativo/propuestas',{productos:A.ids,perfil:A.perfil,duracionSeg:A.duracion}).then(function(r){
    A.ocupado=false;A.propuestas=r.propuestas;A.fuente=r.fuente;A.avisosProp=r.avisos||[];pintarConfig();pintarPropuestas();
    var el=$('#anPropuestas');if(el)el.scrollIntoView({behavior:'smooth',block:'start'});
  },function(e){A.ocupado=false;pintarConfig();err(e)});
}
function pintarPropuestas(){
  var el=$('#anPropuestas');if(!el)return;
  if(!A.propuestas){el.innerHTML='';return}
  el.innerHTML='<div class="card"><div class="pf"><h3 style="margin:0">2. Elige una propuesta</h3><span class="small muted">Generadas con: '+esc(NOMBRE_FUENTE[A.fuente]||A.fuente)+'</span></div>'+
    (A.avisosProp.length?'<div class="callout sun small">'+A.avisosProp.map(esc).join('<br>')+'</div>':'')+
    '<div class="an-props">'+A.propuestas.map(function(p,i){var s=p.storyboard;
      return '<div class="an-prop"><div class="pf"><b>Propuesta '+(i+1)+'</b><span class="badge-mini">'+esc(NOMBRE_FUENTE[p.fuente]||p.fuente)+'</span></div>'+
        '<p class="an-gancho">«'+esc(s.escenas[0].textoPrincipal)+'»</p>'+
        '<p class="small muted" style="margin:0">'+esc(s.titulo)+'</p>'+
        '<ol class="an-escenas-mini">'+s.escenas.map(function(e){var t=tipo(e.tipo);return '<li><b>'+esc(t?t.nombre:e.tipo)+'</b>'+(e.textoPrincipal?' · '+esc(e.textoPrincipal):'')+'</li>'}).join('')+'</ol>'+
        '<p class="small muted" style="margin:0">'+s.escenas.length+' escenas · '+esc(s.duracionSeg)+' s · música '+esc(nombre(A.cat.musica,s.musica.pista))+'</p>'+
        '<button class="btn primary sm" type="button" data-elegir="'+i+'"><i class="bi bi-pencil" aria-hidden="true"></i>Editar esta</button></div>'}).join('')+'</div></div>';
  el.querySelector('.an-props').addEventListener('click',function(e){var b=e.target.closest('[data-elegir]');if(!b)return;
    if(A.sb&&!confirm('Se reemplazará el anuncio que estás editando. ¿Continuar?'))return;
    A.sb=copia(A.propuestas[+b.dataset.elegir].storyboard);A.abierta=0;A.props=null;guardar();pintarEditor();vista(true);
    var ed=$('#anEditor');if(ed)ed.scrollIntoView({behavior:'smooth',block:'start'})});
}

/* ---------------- editor ---------------- */
function tipo(id){return porId(A.cat.tiposEscena,id)}
function nombre(lista,id){var x=porId(lista,id);return x?x.nombre:id}
function opciones(lista,actual){return lista.map(function(x){return opt(x.id,x.nombre,x.id===actual,x.finalidad)}).join('')}
/* Segundo en que la escena ya se ve completa (después de la transición de entrada). */
function verEscena(i){var e=escenasDibujadas()[i];return inicioEscena(i)+Math.min((+e.duracionSeg||1)*0.45,1.2)}
// Con los tiempos que dibuja el reproductor (alineados al ritmo de la música en el servidor) si corresponden a este storyboard.
function escenasDibujadas(){var p=A.props&&A.props.storyboard;return p&&p.escenas.length===A.sb.escenas.length?p.escenas:A.sb.escenas}
function inicioEscena(i){var t=0,l=escenasDibujadas();for(var j=0;j<i;j++){var e=l[j],tr=porId(A.cat.transiciones,e.transicion);t+=(+e.duracionSeg||0)-(tr?tr.duracionSeg:0)}return t}

function pintarEditor(){
  var el=$('#anEditor');if(!el)return;
  destruirReproductor();
  if(!A.sb){el.innerHTML='';return}
  el.innerHTML='<div class="card"><div class="pf"><h3 style="margin:0">3. Edita y revisa</h3><span class="small muted" id="anDuracion"></span></div>'+
    '<div class="an-editor"><div class="an-col-rep"><div id="anPlayer" class="an-player"><p class="small muted">Preparando la vista previa…</p></div>'+
      '<p class="small muted" style="margin:0">La vista previa usa las mismas escenas que el video final. Los cambios se ven al instante, sin generar el video.</p></div>'+
    '<div class="an-col-panel"><div id="anProblemas"></div><div id="anPanel"></div></div></div></div>'+
    '<div class="card" id="anExportar"></div>';
  pintarPanel();pintarProblemas();pintarExportar();
}

function pintarPanel(){
  var el=$('#anPanel');if(!el||!A.sb)return;
  var s=A.sb,c=A.ctx.estado.configuracion;
  var canales=A.cat.canalesCta.filter(function(x){return x.id==='whatsapp'?!!c.whatsApp:x.id==='telefono'?!!c.telefono:true});
  var pistas=A.cat.musica.filter(function(x){return x.id!=='propia'||!!c.musicaArchivo});
  el.innerHTML='<div class="an-global form">'+
    PC.fld('anG_titulo','Título interno','<input class="inp" id="anG_titulo" data-g="titulo" maxlength="80" value="'+esc(s.titulo)+'">','Solo para identificar el anuncio; no aparece en el video.',true)+
    PC.fld('anG_pista','Música','<select class="sel" id="anG_pista" data-g="musica.pista">'+opciones(pistas,s.musica.pista)+'</select>')+
    PC.fld('anG_vol','Volumen','<input class="inp" id="anG_vol" type="range" min="0" max="1" step="0.05" data-g="musica.volumen" value="'+esc(s.musica.volumen)+'">')+
    PC.fld('anG_canal','Llamado por','<select class="sel" id="anG_canal" data-g="cta.canal">'+opciones(canales,s.cta.canal)+'</select>')+
    PC.fld('anG_cta','Texto del botón','<input class="inp" id="anG_cta" data-g="cta.texto" maxlength="'+A.cat.maxTextoCta+'" value="'+esc(s.cta.texto)+'">','De la identidad visual; puedes ajustarlo para este anuncio.')+
    PC.fld('anG_cta2','Debajo del botón','<input class="inp" id="anG_cta2" data-g="cta.textoSecundario" maxlength="'+A.cat.maxTextoCtaSecundario+'" value="'+esc(s.cta.textoSecundario||'')+'">','',true)+
  '</div><div class="an-escenas">'+s.escenas.map(escenaHtml).join('')+'</div>';
}

function escenaHtml(e,i){
  var t=tipo(e.tipo)||{},abierta=A.abierta===i,p=e.productoId?producto(e.productoId):null;
  var fotos=p&&p.fotos?p.fotos:[];
  var h='<div class="an-escena'+(abierta?' abierta':'')+'" data-i="'+i+'">'+
    '<button type="button" class="an-esc-cab" data-abrir="'+i+'"><span class="an-num">'+(i+1)+'</span><b>'+esc(t.nombre||e.tipo)+'</b>'+
    '<span class="an-esc-txt">'+esc(e.textoPrincipal||(p?p.nombre:''))+'</span><span class="small muted">'+esc(e.duracionSeg)+' s</span><span class="an-esc-mal" data-mal="'+i+'" hidden><i class="bi bi-exclamation-triangle" aria-hidden="true"></i></span></button>';
  if(!abierta)return h+'</div>';
  var campo=function(k){return 'data-e="'+i+'" data-k="'+k+'"'};
  h+='<div class="an-esc-cuerpo"><p class="small muted" style="margin:0">'+esc(t.finalidad||'')+'</p><div class="form">'+
    PC.fld('anE'+i+'_tp','Texto principal'+(t.textoPrincipalObligatorio?'':' (opcional)'),'<input class="inp" id="anE'+i+'_tp" '+campo('textoPrincipal')+' maxlength="'+t.maxTextoPrincipal+'" value="'+esc(e.textoPrincipal)+'">','Hasta '+t.maxTextoPrincipal+' caracteres.',true)+
    PC.fld('anE'+i+'_ts','Texto secundario (opcional)','<input class="inp" id="anE'+i+'_ts" '+campo('textoSecundario')+' maxlength="'+t.maxTextoSecundario+'" value="'+esc(e.textoSecundario||'')+'">','',true)+
    PC.fld('anE'+i+'_d','Duración (s)','<input class="inp num" id="anE'+i+'_d" type="number" step="0.1" min="'+t.duracionMin+'" max="'+t.duracionMax+'" '+campo('duracionSeg')+' value="'+esc(e.duracionSeg)+'">',t.duracionMin+' a '+t.duracionMax+' s')+
    (fotos.length?PC.fld('anE'+i+'_f','Foto','<div class="row"><select class="sel" id="anE'+i+'_f" '+campo('fotoId')+'>'+fotos.map(function(f,j){return opt(f.id,'Foto '+(j+1)+(f.principal?' (principal)':''),f.id===e.fotoId)}).join('')+'</select>'+
      '<img class="an-mini" src="'+esc((porId(fotos,e.fotoId)||fotos[0]).url)+'" alt=""></div>'):'')+
    PC.fld('anE'+i+'_at','Animación del texto','<select class="sel" id="anE'+i+'_at" '+campo('animacionTexto')+'>'+opciones(A.cat.animacionesTexto,e.animacionTexto)+'</select>')+
    PC.fld('anE'+i+'_en','Entrada','<select class="sel" id="anE'+i+'_en" '+campo('entrada')+'>'+opciones(A.cat.entradas,e.entrada)+'</select>')+
    PC.fld('anE'+i+'_sa','Salida','<select class="sel" id="anE'+i+'_sa" '+campo('salida')+'>'+opciones(A.cat.salidas,e.salida)+'</select>')+
    PC.fld('anE'+i+'_ca','Cámara','<select class="sel" id="anE'+i+'_ca" '+campo('camara')+'>'+opciones(A.cat.camaras,e.camara)+'</select>')+
    (i<A.sb.escenas.length-1?PC.fld('anE'+i+'_tr','Transición a la siguiente','<select class="sel" id="anE'+i+'_tr" '+campo('transicion')+'>'+opciones(A.cat.transiciones,e.transicion)+'</select>'):'')+
    '<div class="f full"><label>Efectos (hasta '+A.cat.maxEfectosPorEscena+')</label><div class="an-checks">'+A.cat.efectos.map(function(x){
      return '<label title="'+esc(x.finalidad)+'"><input type="checkbox" data-e="'+i+'" data-lista="efectos" value="'+esc(x.id)+'"'+(e.efectos.indexOf(x.id)>=0?' checked':'')+'> '+esc(x.nombre)+'</label>'}).join('')+'</div></div>'+
    '<div class="f full"><label>Sonidos (hasta '+A.cat.maxSonidosPorEscena+')</label><div class="an-checks">'+A.cat.sonidos.map(function(x){
      return '<label title="'+esc(x.finalidad)+'"><input type="checkbox" data-e="'+i+'" data-lista="sonidos" value="'+esc(x.id)+'"'+(e.sonidos.indexOf(x.id)>=0?' checked':'')+'> '+esc(x.nombre)+'</label>'}).join('')+'</div></div>'+
    '</div><div class="an-err" data-err="'+i+'"></div>'+
    '<div class="row"><button class="btn sm" type="button" data-ver="'+i+'"><i class="bi bi-play-circle" aria-hidden="true"></i>Ver esta escena</button>'+
    '<input class="inp" data-indicacion="'+i+'" maxlength="200" placeholder="Indicación opcional (p. ej. «más divertido»)" style="flex:1 1 200px">'+
    '<button class="btn sm" type="button" data-regen="'+i+'"><i class="bi bi-arrow-repeat" aria-hidden="true"></i>Regenerar escena</button></div></div>';
  return h+'</div>';
}

function enlazarEditor(){
  var el=raiz();if(!el||el.dataset.enlazado)return;el.dataset.enlazado='1';
  el.addEventListener('input',cambio);el.addEventListener('change',cambio);
  el.addEventListener('click',function(ev){
    var b=ev.target.closest('[data-abrir]');
    if(b){var i=+b.dataset.abrir;A.abierta=A.abierta===i?-1:i;pintarPanel();pintarProblemas();if(A.abierta>=0&&A.rep)A.rep.irA(verEscena(i));return}
    var v=ev.target.closest('[data-ver]');if(v&&A.rep){A.rep.irA(verEscena(+v.dataset.ver));return}
    var r=ev.target.closest('[data-regen]');if(r){regenerar(+r.dataset.regen,r);return}
  });
}
function cambio(ev){
  var t=ev.target;if(!A.sb||!t.closest('#anPanel'))return;
  if(t.dataset.g){var k=t.dataset.g,v=t.type==='range'?+t.value:t.value;
    if(k==='titulo')A.sb.titulo=v;else if(k==='musica.pista')A.sb.musica.pista=v;else if(k==='musica.volumen')A.sb.musica.volumen=v;
    else if(k==='cta.canal'){A.sb.cta.canal=v;var id=A.ctx.estado.configuracion.identidad||{};
      A.sb.cta.texto=v==='whatsapp'?id.ctaWhatsApp:v==='telefono'?id.ctaTelefono:id.ctaMensaje;if(ev.type==='change'){var x=$('#anG_cta');if(x)x.value=A.sb.cta.texto||''}}
    else if(k==='cta.texto')A.sb.cta.texto=v;else if(k==='cta.textoSecundario')A.sb.cta.textoSecundario=v;
  }else if(t.dataset.lista){
    if(ev.type!=='change')return;
    var e=A.sb.escenas[+t.dataset.e],l=e[t.dataset.lista],max=t.dataset.lista==='efectos'?A.cat.maxEfectosPorEscena:A.cat.maxSonidosPorEscena;
    if(t.checked){if(l.length>=max){t.checked=false;PC.toast('Máximo '+max+' por escena: quita uno primero.');return}l.push(t.value)}
    else l.splice(l.indexOf(t.value),1);
  }else if(t.dataset.k){
    var e2=A.sb.escenas[+t.dataset.e],k2=t.dataset.k;
    e2[k2]=k2==='duracionSeg'?(+t.value||0):t.value;
    if(k2==='fotoId'){var p=producto(e2.productoId),f=p&&porId(p.fotos||[],t.value),img=t.parentNode.querySelector('.an-mini');if(img&&f)img.src=f.url}
    if(k2==='textoPrincipal'||k2==='duracionSeg'){var cab=document.querySelector('.an-escena[data-i="'+t.dataset.e+'"] .an-esc-'+(k2==='textoPrincipal'?'txt':'cab .small'));if(cab)cab.textContent=k2==='textoPrincipal'?t.value:t.value+' s'}
  }else return;
  guardar();vista(false);
}

/* Valida en el servidor y actualiza el reproductor (sin render). */
function vista(inmediato){
  clearTimeout(A.tVista);
  A.tVista=setTimeout(function(){
    var n=++A.pide;
    PC.api('POST','videos/anuncios/vista',{productos:A.ids.length?A.ids:null,storyboard:A.sb,formato:A.formato}).then(function(r){
      if(n!==A.pide)return;
      A.valido=r.valido;A.errores=r.errores||[];A.avisos=r.avisos||[];
      if(r.valido){A.props=r.props;A.calidad=r.calidad;reproducir()}
      revisarTextos();pintarProblemas();pintarExportar();
    },function(e){if(n===A.pide){A.errores=[{ruta:'',mensaje:e.mensaje||'No se pudo validar.'}];A.valido=false;pintarProblemas()}});
  },inmediato?0:350);
}

/* Legibilidad de cada texto, medida con el mismo cálculo que el render (anuncio/calidad.ts en el reproductor). */
function revisarTextos(){
  A.textos=window.PCReproductor&&window.PCReproductor.revisarTextos&&A.props?window.PCReproductor.revisarTextos(A.props):null;
}

function pintarProblemas(){
  var el=$('#anProblemas');if(!el)return;
  var etiqueta=function(ruta){var m=/^escenas\[(\d+)\]/.exec(ruta||'');if(!m)return '';var e=A.sb.escenas[+m[1]],t=e&&tipo(e.tipo);return 'Escena '+(+m[1]+1)+(t?' ('+t.nombre+')':'')+': '};
  el.innerHTML=(!A.valido?'<div class="callout bad"><b>Por corregir</b> <span class="small">(la vista previa muestra la última versión válida)</span><ul>'+A.errores.map(function(x){return '<li>'+esc(etiqueta(x.ruta)+x.mensaje)+'</li>'}).join('')+'</ul></div>':'')+
    (A.avisos.length?'<div class="callout sun"><ul>'+A.avisos.map(function(x){return '<li>'+esc(etiqueta(x.ruta)+x.mensaje)+'</li>'}).join('')+'</ul></div>':'');
  document.querySelectorAll('[data-mal]').forEach(function(x){x.hidden=true});
  document.querySelectorAll('[data-err]').forEach(function(x){x.innerHTML=''});
  A.errores.concat(A.valido&&A.textos?A.textos:[]).forEach(function(x){var m=/^escenas\[(\d+)\]/.exec(x.ruta||'');if(!m)return;
    var w=document.querySelector('[data-mal="'+m[1]+'"]');if(w)w.hidden=false;
    var d=document.querySelector('[data-err="'+m[1]+'"]');if(d)d.innerHTML+='<div class="small an-err-txt">'+esc(x.mensaje)+'</div>'});
  var dur=$('#anDuracion');if(dur&&A.props)dur.textContent=A.props.storyboard.duracionSeg+' s · '+A.props.storyboard.escenas.length+' escenas';
}

function regenerar(i,boton){
  var e=A.sb.escenas[i],ind=document.querySelector('[data-indicacion="'+i+'"]');
  boton.disabled=true;boton.textContent='Regenerando…';
  PC.api('POST','videos/creativo/regenerar-escena',{productos:A.ids.length?A.ids:null,storyboard:A.sb,escenaId:e.id,indicacion:ind?ind.value:''}).then(function(r){
    A.sb=r.storyboard;guardar();pintarPanel();vista(true);
    PC.toast('Escena regenerada ('+(NOMBRE_FUENTE[r.fuente]||r.fuente)+')'+(r.avisos&&r.avisos.length?': '+r.avisos[0]:''));
    if(A.rep)A.rep.irA(verEscena(i));
  },function(x){boton.disabled=false;boton.innerHTML='<i class="bi bi-arrow-repeat" aria-hidden="true"></i>Regenerar escena';err(x)});
}

/* ---------------- reproductor (Remotion Player empaquetado en video-promos/dist/reproductor) ---------------- */
var cargaRep=null;
function cargarReproductor(){
  if(window.PCReproductor)return Promise.resolve();
  if(cargaRep)return cargaRep;
  cargaRep=PC.api('GET','videos/editor/estado').then(function(e){
    if(!e.listo)throw {mensaje:e.mensaje};
    return new Promise(function(ok,mal){
      var v='?v='+encodeURIComponent(e.version);
      var css=document.createElement('link');css.rel='stylesheet';css.href='/api/videos/editor/archivo/reproductor.css'+v;document.head.appendChild(css);
      var s=document.createElement('script');s.src='/api/videos/editor/archivo/reproductor.js'+v;s.onload=function(){ok()};s.onerror=function(){mal({mensaje:'No se pudo cargar el reproductor.'})};document.head.appendChild(s);
    });
  });
  cargaRep.catch(function(){cargaRep=null});
  return cargaRep;
}
function reproducir(){
  var el=$('#anPlayer');if(!el||!A.props)return;
  if(A.rep){A.rep.actualizar(A.props);return}
  cargarReproductor().then(function(){
    el=$('#anPlayer');if(!el||!A.props||A.rep)return;
    el.innerHTML='';A.rep=window.PCReproductor.montar(el,A.props,{staticBase:'/api/videos/editor/public'});
    revisarTextos();pintarProblemas();pintarExportar();
  },function(e){el.innerHTML='<div class="callout sun small"><b>Vista previa no disponible.</b> '+esc(e.mensaje||'')+'</div>'});
}
/* ---------------- calidad y exportación (Fase 7) ---------------- */
function etiquetaEscena(ruta){var m=/^escenas\[(\d+)\]/.exec(ruta||'');if(!m)return '';var e=A.sb.escenas[+m[1]],t=e&&tipo(e.tipo);return 'Escena '+(+m[1]+1)+(t?' ('+t.nombre+')':'')+': '}
function pintarExportar(){
  var el=$('#anExportar');if(!el||!A.sb)return;
  var textos=A.textos||[],errTxt=textos.filter(function(x){return x.nivel==='error'});
  var extra={legibilidad:{nivel:errTxt.length?'error':textos.length?'aviso':'ok',problemas:textos.map(function(x){return etiquetaEscena(x.ruta)+x.mensaje})}};
  var apto=A.valido&&A.calidad&&A.calidad.apto&&!errTxt.length&&!!A.textos;
  var motivo=!A.valido?'Corrige los errores del anuncio.':!A.calidad?'Revisando…':!A.textos?'Esperando la vista previa para medir los textos.':!apto?'Corrige lo marcado en rojo.':'';
  var ocupado=!!A.trabajo;
  el.innerHTML='<div class="pf"><h3 style="margin:0">4. Calidad y exportación</h3><span class="small muted">MP4 vertical 1080 × 1920 · 30 FPS · H.264 · AAC</span></div>'+
    (A.calidad&&A.valido?window.PCVID.calidadHtml(A.calidad.revisiones,extra):'<p class="small muted">'+esc(motivo)+'</p>')+
    '<div class="row"><button class="btn" type="button" id="anPrevia"'+(apto&&!ocupado?'':' disabled')+'><i class="bi bi-film" aria-hidden="true"></i>Vista previa en video (media resolución)</button>'+
    '<button class="btn primary" type="button" id="anGenerar"'+(apto&&!ocupado?'':' disabled')+'><i class="bi bi-download" aria-hidden="true"></i>Exportar MP4</button>'+
    (motivo&&A.calidad?'<span class="small muted">'+esc(motivo)+'</span>':'')+'</div>'+
    '<div id="anTrabajo"></div>';
  $('#anPrevia').addEventListener('click',function(){exportar(true)});
  $('#anGenerar').addEventListener('click',function(){exportar(false)});
  if(A.trabajo)seguir(A.trabajo);
}
function exportar(previa){
  PC.api('POST','videos/anuncios/generar',{productos:A.ids.length?A.ids:null,storyboard:A.sb,formato:A.formato,vistaPrevia:previa}).then(function(r){
    A.trabajo=r.id;pintarExportar();
  },function(e){err(e);if(e&&e.datos&&e.datos.calidad){A.calidad=e.datos.calidad;pintarExportar()}});
}
var ESTADOS={en_cola:'En cola',renderizando:'Generando',listo:'Listo',error:'Error',cancelado:'Cancelado'};
function seguir(id){
  clearTimeout(A.timer);
  PC.api('GET','videos/trabajos/'+id).then(function(t){
    var el=$('#anTrabajo');if(!el){A.timer=setTimeout(function(){seguir(id)},1500);return}
    var pct=Math.round((+t.progreso||0)*100),archivo=(t.calidad||[]).filter(function(r){return r.id==='archivo'});
    if(t.estado==='listo'){
      var url='/api/videos/trabajos/'+encodeURIComponent(t.id)+'/archivo';
      el.innerHTML='<div class="vid-listo"><video src="'+url+'" controls playsinline class="vid-player"></video><div>'+
        '<div class="row"><a class="btn primary" href="'+url+'?descargar=true" download><i class="bi bi-download" aria-hidden="true"></i>Descargar MP4</a>'+
        '<span class="small muted">'+(t.vistaPrevia?'Vista previa (media resolución, no se guarda en el historial)':'Guardado en el historial de Video carrusel')+'</span></div>'+
        window.PCVID.calidadHtml(archivo)+'</div></div>';
      A.trabajo=null;var b1=$('#anPrevia'),b2=$('#anGenerar');if(b1&&A.calidad&&A.calidad.apto){b1.disabled=false;b2.disabled=false}
      if(!t.vistaPrevia)window.PCVID.recargarHistorial();return;
    }
    if(t.estado==='error'||t.estado==='cancelado'){
      el.innerHTML='<div class="callout bad"><b>'+(t.estado==='error'?'No se pudo generar el video.':'Cancelado.')+'</b> '+esc(t.error||'')+'</div>'+window.PCVID.calidadHtml(archivo);
      A.trabajo=null;pintarExportarBotones();return;
    }
    el.innerHTML='<div class="vid-prog"><div class="small"><b>'+esc(ESTADOS[t.estado]||t.estado)+'</b> · '+esc(t.etapa||'')+' · '+pct+' %</div>'+
      '<div class="vid-barra" role="progressbar" aria-valuenow="'+pct+'" aria-valuemin="0" aria-valuemax="100"><i style="width:'+pct+'%"></i></div>'+
      '<button class="btn sm" type="button" id="anCancelar">Cancelar</button></div>';
    $('#anCancelar').addEventListener('click',function(){PC.api('POST','videos/trabajos/'+id+'/cancelar',{}).then(null,err)});
    A.timer=setTimeout(function(){seguir(id)},1500);
  },function(e){err(e);A.trabajo=null;pintarExportarBotones()});
}
function pintarExportarBotones(){var ok=A.valido&&A.calidad&&A.calidad.apto&&A.textos&&!A.textos.some(function(x){return x.nivel==='error'});
  ['#anPrevia','#anGenerar'].forEach(function(s){var b=$(s);if(b)b.disabled=!ok})}

function destruirReproductor(){if(A.rep){try{A.rep.destruir()}catch(e){}A.rep=null}}

window.PCVIDANUNCIO={montar:function(ctx){montar(ctx);enlazarEditor()},detener:destruirReproductor,reanudar:function(){if(A.sb&&A.props)reproducir()}};
})();
