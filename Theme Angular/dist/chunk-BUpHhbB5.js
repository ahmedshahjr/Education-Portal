import {$ as $c,v as vy,b as bg}from'./chunk-BjXAEjYj.js';import {_}from'./chunk-1jxuL18a.js';import {au as ht,av as eh,aw as Ce,a4 as W,ax as Wl,$ as $_,E as Eg,ay as vt,A as An$1,az as lh,aA as qe,O as Oa,aB as tr,a1 as Jp,aC as Mt,a as Eb,D as Db,M as Mb,aD as Vh,aE as Oh,aF as jo$1,aG as Dh,aH as Sh,aI as ra,aJ as Ht,aK as Ph,aL as Tl,aM as Ut,aN as Ll,B as MI,aO as oe,aP as he,aQ as gx,y as ya,F as FN,n as nf,c as cD,aR as t_,U as UM,ab as HM,af as sA,a8 as mD,W as dN,s as sS,d as aD,aS as r_,b as $M,ai as cA,K as Kf,aT as Zf,j as Ad,aU as Xf,aV as bl,aW as fr,k as ka,C as S,ac as uf,aX as Po$1,aY as rE,aZ as z,Z as nn$1,a_ as Mo$1,a$ as ja$1,b0 as Al,b1 as Ix,b2 as GD,b3 as jN,b4 as $D,b5 as Xe,b6 as Zi,b7 as Ld,b8 as La,b9 as go$1,ba as _o$1,bb as fo$1,bc as zd,bd as Nd,be as Hd,bf as Gd,bg as Yd,bh as jd,bi as nr,bj as pd,a0 as _d,bk as $t,bl as Na,bm as QM,a9 as jM,bn as kh,bo as Ph$1,aa as BM,bp as qN,bq as wi$1,br as Sl,bs as $e,bt as Kw,bu as gd,f as fb,bv as eg,bw as Ya,a2 as Gn$1,bx as Vn$1,by as zt,bz as zn$1,bA as Kt,bB as Hn$1,P as wn$1,R as Xa,V as ya$1,al as sD,ad as VD,bC as hl,bD as gn$1,bE as pl,bF as mp,bG as hp,Y as Yv,bH as Ht$1,S as Sb,bI as Xt,I as Ib,bJ as E,e as ED,g as cN,u as uN,aj as rN,bK as me,bL as M,bM as ie,bN as x,bO as g,bP as Ke,bQ as th,bR as O,bS as fi,bT as Ar,bU as jt,a3 as LG,a5 as Lo$1,bV as lx,bW as iN,bX as sN,bY as MD,a6 as z$1,bZ as li,b_ as Wt,b$ as ec,c0 as ar,c1 as Kl,c2 as _D,an as F,ao as D,at as Iy,c3 as ab}from'./main-V7QBJHRX.js';import {HighlightLineNumbers as le}from'./chunk-CxEeylv5.js';var Ao=D((di,ki)=>{"use strict";(function(ge,E){if(typeof di=="object"&&typeof ki=="object")ki.exports=E();else if(typeof define=="function"&&define.amd)define([],E);else {var U=E();for(var r in U)(typeof di=="object"?di:ge)[r]=U[r];}})(self,function(){return (function(){var O={3099:(function(r){r.exports=function(v){if(typeof v!="function")throw TypeError(String(v)+" is not a function");return v};}),6077:(function(r,v,a){var o=a(111);r.exports=function(s){if(!o(s)&&s!==null)throw TypeError("Can't set "+String(s)+" as a prototype");return s};}),1223:(function(r,v,a){var o=a(5112),s=a(30),l=a(3070),p=o("unscopables"),g=Array.prototype;g[p]==null&&l.f(g,p,{configurable:!0,value:s(null)}),r.exports=function(u){g[p][u]=!0;};}),1530:(function(r,v,a){"use strict";var o=a(8710).charAt;r.exports=function(s,l,p){return l+(p?o(s,l).length:1)};}),5787:(function(r){r.exports=function(v,a,o){if(!(v instanceof a))throw TypeError("Incorrect "+(o?o+" ":"")+"invocation");return v};}),9670:(function(r,v,a){var o=a(111);r.exports=function(s){if(!o(s))throw TypeError(String(s)+" is not an object");return s};}),4019:(function(r){r.exports=typeof ArrayBuffer<"u"&&typeof DataView<"u";}),260:(function(r,v,a){"use strict";var o=a(4019),s=a(9781),l=a(7854),p=a(111),g=a(6656),u=a(648),x=a(8880),M=a(1320),A=a(3070).f,I=a(9518),k=a(7674),F=a(5112),Y=a(9711),D=l.Int8Array,j=D&&D.prototype,H=l.Uint8ClampedArray,J=H&&H.prototype,z=D&&I(D),B=j&&I(j),R=Object.prototype,G=R.isPrototypeOf,V=F("toStringTag"),$=Y("TYPED_ARRAY_TAG"),q=o&&!!k&&u(l.opera)!=="Opera",oe=!1,ie,re={Int8Array:1,Uint8Array:1,Uint8ClampedArray:1,Int16Array:2,Uint16Array:2,Int32Array:4,Uint32Array:4,Float32Array:4,Float64Array:8},ce={BigInt64Array:8,BigUint64Array:8},Te=function(Fe){if(!p(Fe))return !1;var Pe=u(Fe);return Pe==="DataView"||g(re,Pe)||g(ce,Pe)},De=function(be){if(!p(be))return !1;var Fe=u(be);return g(re,Fe)||g(ce,Fe)},we=function(be){if(De(be))return be;throw TypeError("Target is not a typed array")},Ue=function(be){if(k){if(G.call(z,be))return be}else for(var Fe in re)if(g(re,ie)){var Pe=l[Fe];if(Pe&&(be===Pe||G.call(Pe,be)))return be}throw TypeError("Target is not a typed array constructor")},Le=function(be,Fe,Pe){if(s){if(Pe)for(var Oe in re){var _e=l[Oe];_e&&g(_e.prototype,be)&&delete _e.prototype[be];}(!B[be]||Pe)&&M(B,be,Pe?Fe:q&&j[be]||Fe);}},Be=function(be,Fe,Pe){var Oe,_e;if(s){if(k){if(Pe)for(Oe in re)_e=l[Oe],_e&&g(_e,be)&&delete _e[be];if(!z[be]||Pe)try{return M(z,be,Pe?Fe:q&&D[be]||Fe)}catch(dt){}else return}for(Oe in re)_e=l[Oe],_e&&(!_e[be]||Pe)&&M(_e,be,Fe);}};for(ie in re)l[ie]||(q=!1);if((!q||typeof z!="function"||z===Function.prototype)&&(z=function(){throw TypeError("Incorrect invocation")},q))for(ie in re)l[ie]&&k(l[ie],z);if((!q||!B||B===R)&&(B=z.prototype,q))for(ie in re)l[ie]&&k(l[ie].prototype,B);if(q&&I(J)!==B&&k(J,B),s&&!g(B,V)){oe=!0,A(B,V,{get:function(){return p(this)?this[$]:void 0}});for(ie in re)l[ie]&&x(l[ie],$,ie);}r.exports={NATIVE_ARRAY_BUFFER_VIEWS:q,TYPED_ARRAY_TAG:oe&&$,aTypedArray:we,aTypedArrayConstructor:Ue,exportTypedArrayMethod:Le,exportTypedArrayStaticMethod:Be,isView:Te,isTypedArray:De,TypedArray:z,TypedArrayPrototype:B};}),3331:(function(r,v,a){"use strict";var o=a(7854),s=a(9781),l=a(4019),p=a(8880),g=a(2248),u=a(7293),x=a(5787),M=a(9958),A=a(7466),I=a(7067),k=a(1179),F=a(9518),Y=a(7674),D=a(8006).f,j=a(3070).f,H=a(1285),J=a(8003),z=a(9909),B=z.get,R=z.set,G="ArrayBuffer",V="DataView",$="prototype",q="Wrong length",oe="Wrong index",ie=o[G],re=ie,ce=o[V],Te=ce&&ce[$],De=Object.prototype,we=o.RangeError,Ue=k.pack,Le=k.unpack,Be=function(ae){return [ae&255]},be=function(ae){return [ae&255,ae>>8&255]},Fe=function(ae){return [ae&255,ae>>8&255,ae>>16&255,ae>>24&255]},Pe=function(ae){return ae[3]<<24|ae[2]<<16|ae[1]<<8|ae[0]},Oe=function(ae){return Ue(ae,23,4)},_e=function(ae){return Ue(ae,52,8)},dt=function(ae,Z){j(ae[$],Z,{get:function(){return B(this)[Z]}});},$e=function(ae,Z,ne,fe){var He=I(ne),Ze=B(ae);if(He+Z>Ze.byteLength)throw we(oe);var ct=B(Ze.buffer).bytes,tt=He+Ze.byteOffset,Re=ct.slice(tt,tt+Z);return fe?Re:Re.reverse()},Je=function(ae,Z,ne,fe,He,Ze){var ct=I(ne),tt=B(ae);if(ct+Z>tt.byteLength)throw we(oe);for(var Re=B(tt.buffer).bytes,Ae=ct+tt.byteOffset,Vt=fe(+He),bt=0;bt<Z;bt++)Re[Ae+bt]=Vt[Ze?bt:Z-bt-1];};if(!l)re=function(Z){x(this,re,G);var ne=I(Z);R(this,{bytes:H.call(new Array(ne),0),byteLength:ne}),s||(this.byteLength=ne);},ce=function(Z,ne,fe){x(this,ce,V),x(Z,re,V);var He=B(Z).byteLength,Ze=M(ne);if(Ze<0||Ze>He)throw we("Wrong offset");if(fe=fe===void 0?He-Ze:A(fe),Ze+fe>He)throw we(q);R(this,{buffer:Z,byteLength:fe,byteOffset:Ze}),s||(this.buffer=Z,this.byteLength=fe,this.byteOffset=Ze);},s&&(dt(re,"byteLength"),dt(ce,"buffer"),dt(ce,"byteLength"),dt(ce,"byteOffset")),g(ce[$],{getInt8:function(Z){return $e(this,1,Z)[0]<<24>>24},getUint8:function(Z){return $e(this,1,Z)[0]},getInt16:function(Z){var ne=$e(this,2,Z,arguments.length>1?arguments[1]:void 0);return (ne[1]<<8|ne[0])<<16>>16},getUint16:function(Z){var ne=$e(this,2,Z,arguments.length>1?arguments[1]:void 0);return ne[1]<<8|ne[0]},getInt32:function(Z){return Pe($e(this,4,Z,arguments.length>1?arguments[1]:void 0))},getUint32:function(Z){return Pe($e(this,4,Z,arguments.length>1?arguments[1]:void 0))>>>0},getFloat32:function(Z){return Le($e(this,4,Z,arguments.length>1?arguments[1]:void 0),23)},getFloat64:function(Z){return Le($e(this,8,Z,arguments.length>1?arguments[1]:void 0),52)},setInt8:function(Z,ne){Je(this,1,Z,Be,ne);},setUint8:function(Z,ne){Je(this,1,Z,Be,ne);},setInt16:function(Z,ne){Je(this,2,Z,be,ne,arguments.length>2?arguments[2]:void 0);},setUint16:function(Z,ne){Je(this,2,Z,be,ne,arguments.length>2?arguments[2]:void 0);},setInt32:function(Z,ne){Je(this,4,Z,Fe,ne,arguments.length>2?arguments[2]:void 0);},setUint32:function(Z,ne){Je(this,4,Z,Fe,ne,arguments.length>2?arguments[2]:void 0);},setFloat32:function(Z,ne){Je(this,4,Z,Oe,ne,arguments.length>2?arguments[2]:void 0);},setFloat64:function(Z,ne){Je(this,8,Z,_e,ne,arguments.length>2?arguments[2]:void 0);}});else {if(!u(function(){ie(1);})||!u(function(){new ie(-1);})||u(function(){return new ie,new ie(1.5),new ie(NaN),ie.name!=G})){re=function(Z){return x(this,re),new ie(I(Z))};for(var ye=re[$]=ie[$],le=D(ie),ue=0,he;le.length>ue;)(he=le[ue++])in re||p(re,he,ie[he]);ye.constructor=re;}Y&&F(Te)!==De&&Y(Te,De);var de=new ce(new re(2)),xe=Te.setInt8;de.setInt8(0,2147483648),de.setInt8(1,2147483649),(de.getInt8(0)||!de.getInt8(1))&&g(Te,{setInt8:function(Z,ne){xe.call(this,Z,ne<<24>>24);},setUint8:function(Z,ne){xe.call(this,Z,ne<<24>>24);}},{unsafe:!0});}J(re,G),J(ce,V),r.exports={ArrayBuffer:re,DataView:ce};}),1048:(function(r,v,a){"use strict";var o=a(7908),s=a(1400),l=a(7466),p=Math.min;r.exports=[].copyWithin||function(u,x){var M=o(this),A=l(M.length),I=s(u,A),k=s(x,A),F=arguments.length>2?arguments[2]:void 0,Y=p((F===void 0?A:s(F,A))-k,A-I),D=1;for(k<I&&I<k+Y&&(D=-1,k+=Y-1,I+=Y-1);Y-- >0;)k in M?M[I]=M[k]:delete M[I],I+=D,k+=D;return M};}),1285:(function(r,v,a){"use strict";var o=a(7908),s=a(1400),l=a(7466);r.exports=function(g){for(var u=o(this),x=l(u.length),M=arguments.length,A=s(M>1?arguments[1]:void 0,x),I=M>2?arguments[2]:void 0,k=I===void 0?x:s(I,x);k>A;)u[A++]=g;return u};}),8533:(function(r,v,a){"use strict";var o=a(2092).forEach,s=a(9341),l=s("forEach");r.exports=l?[].forEach:function(g){return o(this,g,arguments.length>1?arguments[1]:void 0)};}),8457:(function(r,v,a){"use strict";var o=a(9974),s=a(7908),l=a(3411),p=a(7659),g=a(7466),u=a(6135),x=a(1246);r.exports=function(A){var I=s(A),k=typeof this=="function"?this:Array,F=arguments.length,Y=F>1?arguments[1]:void 0,D=Y!==void 0,j=x(I),H=0,J,z,B,R,G,V;if(D&&(Y=o(Y,F>2?arguments[2]:void 0,2)),j!=null&&!(k==Array&&p(j)))for(R=j.call(I),G=R.next,z=new k;!(B=G.call(R)).done;H++)V=D?l(R,Y,[B.value,H],!0):B.value,u(z,H,V);else for(J=g(I.length),z=new k(J);J>H;H++)V=D?Y(I[H],H):I[H],u(z,H,V);return z.length=H,z};}),1318:(function(r,v,a){var o=a(5656),s=a(7466),l=a(1400),p=function(g){return function(u,x,M){var A=o(u),I=s(A.length),k=l(M,I),F;if(g&&x!=x){for(;I>k;)if(F=A[k++],F!=F)return !0}else for(;I>k;k++)if((g||k in A)&&A[k]===x)return g||k||0;return !g&&-1}};r.exports={includes:p(!0),indexOf:p(!1)};}),2092:(function(r,v,a){var o=a(9974),s=a(8361),l=a(7908),p=a(7466),g=a(5417),u=[].push,x=function(M){var A=M==1,I=M==2,k=M==3,F=M==4,Y=M==6,D=M==7,j=M==5||Y;return function(H,J,z,B){for(var R=l(H),G=s(R),V=o(J,z,3),$=p(G.length),q=0,oe=B||g,ie=A?oe(H,$):I||D?oe(H,0):void 0,re,ce;$>q;q++)if((j||q in G)&&(re=G[q],ce=V(re,q,R),M))if(A)ie[q]=ce;else if(ce)switch(M){case 3:return !0;case 5:return re;case 6:return q;case 2:u.call(ie,re);}else switch(M){case 4:return !1;case 7:u.call(ie,re);}return Y?-1:k||F?F:ie}};r.exports={forEach:x(0),map:x(1),filter:x(2),some:x(3),every:x(4),find:x(5),findIndex:x(6),filterOut:x(7)};}),6583:(function(r,v,a){"use strict";var o=a(5656),s=a(9958),l=a(7466),p=a(9341),g=Math.min,u=[].lastIndexOf,x=!!u&&1/[1].lastIndexOf(1,-0)<0,M=p("lastIndexOf"),A=x||!M;r.exports=A?function(k){if(x)return u.apply(this,arguments)||0;var F=o(this),Y=l(F.length),D=Y-1;for(arguments.length>1&&(D=g(D,s(arguments[1]))),D<0&&(D=Y+D);D>=0;D--)if(D in F&&F[D]===k)return D||0;return -1}:u;}),1194:(function(r,v,a){var o=a(7293),s=a(5112),l=a(7392),p=s("species");r.exports=function(g){return l>=51||!o(function(){var u=[],x=u.constructor={};return x[p]=function(){return {foo:1}},u[g](Boolean).foo!==1})};}),9341:(function(r,v,a){"use strict";var o=a(7293);r.exports=function(s,l){var p=[][s];return !!p&&o(function(){p.call(null,l||function(){throw 1},1);})};}),3671:(function(r,v,a){var o=a(3099),s=a(7908),l=a(8361),p=a(7466),g=function(u){return function(x,M,A,I){o(M);var k=s(x),F=l(k),Y=p(k.length),D=u?Y-1:0,j=u?-1:1;if(A<2)for(;;){if(D in F){I=F[D],D+=j;break}if(D+=j,u?D<0:Y<=D)throw TypeError("Reduce of empty array with no initial value")}for(;u?D>=0:Y>D;D+=j)D in F&&(I=M(I,F[D],D,k));return I}};r.exports={left:g(!1),right:g(!0)};}),5417:(function(r,v,a){var o=a(111),s=a(3157),l=a(5112),p=l("species");r.exports=function(g,u){var x;return s(g)&&(x=g.constructor,typeof x=="function"&&(x===Array||s(x.prototype))?x=void 0:o(x)&&(x=x[p],x===null&&(x=void 0))),new(x===void 0?Array:x)(u===0?0:u)};}),3411:(function(r,v,a){var o=a(9670),s=a(9212);r.exports=function(l,p,g,u){try{return u?p(o(g)[0],g[1]):p(g)}catch(x){throw s(l),x}};}),7072:(function(r,v,a){var o=a(5112),s=o("iterator"),l=!1;try{var p=0,g={next:function(){return {done:!!p++}},return:function(){l=!0;}};g[s]=function(){return this},Array.from(g,function(){throw 2});}catch(u){}r.exports=function(u,x){if(!x&&!l)return !1;var M=!1;try{var A={};A[s]=function(){return {next:function(){return {done:M=!0}}}},u(A);}catch(I){}return M};}),4326:(function(r){var v={}.toString;r.exports=function(a){return v.call(a).slice(8,-1)};}),648:(function(r,v,a){var o=a(1694),s=a(4326),l=a(5112),p=l("toStringTag"),g=s((function(){return arguments})())=="Arguments",u=function(x,M){try{return x[M]}catch(A){}};r.exports=o?s:function(x){var M,A,I;return x===void 0?"Undefined":x===null?"Null":typeof(A=u(M=Object(x),p))=="string"?A:g?s(M):(I=s(M))=="Object"&&typeof M.callee=="function"?"Arguments":I};}),9920:(function(r,v,a){var o=a(6656),s=a(3887),l=a(1236),p=a(3070);r.exports=function(g,u){for(var x=s(u),M=p.f,A=l.f,I=0;I<x.length;I++){var k=x[I];o(g,k)||M(g,k,A(u,k));}};}),8544:(function(r,v,a){var o=a(7293);r.exports=!o(function(){function s(){}return s.prototype.constructor=null,Object.getPrototypeOf(new s)!==s.prototype});}),4994:(function(r,v,a){"use strict";var o=a(3383).IteratorPrototype,s=a(30),l=a(9114),p=a(8003),g=a(7497),u=function(){return this};r.exports=function(x,M,A){var I=M+" Iterator";return x.prototype=s(o,{next:l(1,A)}),p(x,I,!1,!0),g[I]=u,x};}),8880:(function(r,v,a){var o=a(9781),s=a(3070),l=a(9114);r.exports=o?function(p,g,u){return s.f(p,g,l(1,u))}:function(p,g,u){return p[g]=u,p};}),9114:(function(r){r.exports=function(v,a){return {enumerable:!(v&1),configurable:!(v&2),writable:!(v&4),value:a}};}),6135:(function(r,v,a){"use strict";var o=a(7593),s=a(3070),l=a(9114);r.exports=function(p,g,u){var x=o(g);x in p?s.f(p,x,l(0,u)):p[x]=u;};}),654:(function(r,v,a){"use strict";var o=a(2109),s=a(4994),l=a(9518),p=a(7674),g=a(8003),u=a(8880),x=a(1320),M=a(5112),A=a(1913),I=a(7497),k=a(3383),F=k.IteratorPrototype,Y=k.BUGGY_SAFARI_ITERATORS,D=M("iterator"),j="keys",H="values",J="entries",z=function(){return this};r.exports=function(B,R,G,V,$,q,oe){s(G,R,V);var ie=function(Fe){if(Fe===$&&we)return we;if(!Y&&Fe in Te)return Te[Fe];switch(Fe){case j:return function(){return new G(this,Fe)};case H:return function(){return new G(this,Fe)};case J:return function(){return new G(this,Fe)}}return function(){return new G(this)}},re=R+" Iterator",ce=!1,Te=B.prototype,De=Te[D]||Te["@@iterator"]||$&&Te[$],we=!Y&&De||ie($),Ue=R=="Array"&&Te.entries||De,Le,Be,be;if(Ue&&(Le=l(Ue.call(new B)),F!==Object.prototype&&Le.next&&(!A&&l(Le)!==F&&(p?p(Le,F):typeof Le[D]!="function"&&u(Le,D,z)),g(Le,re,!0,!0),A&&(I[re]=z))),$==H&&De&&De.name!==H&&(ce=!0,we=function(){return De.call(this)}),(!A||oe)&&Te[D]!==we&&u(Te,D,we),I[R]=we,$)if(Be={values:ie(H),keys:q?we:ie(j),entries:ie(J)},oe)for(be in Be)(Y||ce||!(be in Te))&&x(Te,be,Be[be]);else o({target:R,proto:!0,forced:Y||ce},Be);return Be};}),9781:(function(r,v,a){var o=a(7293);r.exports=!o(function(){return Object.defineProperty({},1,{get:function(){return 7}})[1]!=7});}),317:(function(r,v,a){var o=a(7854),s=a(111),l=o.document,p=s(l)&&s(l.createElement);r.exports=function(g){return p?l.createElement(g):{}};}),8324:(function(r){r.exports={CSSRuleList:0,CSSStyleDeclaration:0,CSSValueList:0,ClientRectList:0,DOMRectList:0,DOMStringList:0,DOMTokenList:1,DataTransferItemList:0,FileList:0,HTMLAllCollection:0,HTMLCollection:0,HTMLFormElement:0,HTMLSelectElement:0,MediaList:0,MimeTypeArray:0,NamedNodeMap:0,NodeList:1,PaintRequestList:0,Plugin:0,PluginArray:0,SVGLengthList:0,SVGNumberList:0,SVGPathSegList:0,SVGPointList:0,SVGStringList:0,SVGTransformList:0,SourceBufferList:0,StyleSheetList:0,TextTrackCueList:0,TextTrackList:0,TouchList:0};}),8113:(function(r,v,a){var o=a(5005);r.exports=o("navigator","userAgent")||"";}),7392:(function(r,v,a){var o=a(7854),s=a(8113),l=o.process,p=l&&l.versions,g=p&&p.v8,u,x;g?(u=g.split("."),x=u[0]+u[1]):s&&(u=s.match(/Edge\/(\d+)/),(!u||u[1]>=74)&&(u=s.match(/Chrome\/(\d+)/),u&&(x=u[1]))),r.exports=x&&+x;}),748:(function(r){r.exports=["constructor","hasOwnProperty","isPrototypeOf","propertyIsEnumerable","toLocaleString","toString","valueOf"];}),2109:(function(r,v,a){var o=a(7854),s=a(1236).f,l=a(8880),p=a(1320),g=a(3505),u=a(9920),x=a(4705);r.exports=function(M,A){var I=M.target,k=M.global,F=M.stat,Y,D,j,H,J,z;if(k?D=o:F?D=o[I]||g(I,{}):D=(o[I]||{}).prototype,D)for(j in A){if(J=A[j],M.noTargetGet?(z=s(D,j),H=z&&z.value):H=D[j],Y=x(k?j:I+(F?".":"#")+j,M.forced),!Y&&H!==void 0){if(typeof J==typeof H)continue;u(J,H);}(M.sham||H&&H.sham)&&l(J,"sham",!0),p(D,j,J,M);}};}),7293:(function(r){r.exports=function(v){try{return !!v()}catch(a){return !0}};}),7007:(function(r,v,a){"use strict";a(4916);var o=a(1320),s=a(7293),l=a(5112),p=a(2261),g=a(8880),u=l("species"),x=!s(function(){var F=/./;return F.exec=function(){var Y=[];return Y.groups={a:"7"},Y},"".replace(F,"$<a>")!=="7"}),M=(function(){return "a".replace(/./,"$0")==="$0"})(),A=l("replace"),I=(function(){return /./[A]?/./[A]("a","$0")==="":!1})(),k=!s(function(){var F=/(?:)/,Y=F.exec;F.exec=function(){return Y.apply(this,arguments)};var D="ab".split(F);return D.length!==2||D[0]!=="a"||D[1]!=="b"});r.exports=function(F,Y,D,j){var H=l(F),J=!s(function(){var $={};return $[H]=function(){return 7},""[F]($)!=7}),z=J&&!s(function(){var $=!1,q=/a/;return F==="split"&&(q={},q.constructor={},q.constructor[u]=function(){return q},q.flags="",q[H]=/./[H]),q.exec=function(){return $=!0,null},q[H](""),!$});if(!J||!z||F==="replace"&&!(x&&M&&!I)||F==="split"&&!k){var B=/./[H],R=D(H,""[F],function($,q,oe,ie,re){return q.exec===p?J&&!re?{done:!0,value:B.call(q,oe,ie)}:{done:!0,value:$.call(oe,q,ie)}:{done:!1}},{REPLACE_KEEPS_$0:M,REGEXP_REPLACE_SUBSTITUTES_UNDEFINED_CAPTURE:I}),G=R[0],V=R[1];o(String.prototype,F,G),o(RegExp.prototype,H,Y==2?function($,q){return V.call($,this,q)}:function($){return V.call($,this)});}j&&g(RegExp.prototype[H],"sham",!0);};}),9974:(function(r,v,a){var o=a(3099);r.exports=function(s,l,p){if(o(s),l===void 0)return s;switch(p){case 0:return function(){return s.call(l)};case 1:return function(g){return s.call(l,g)};case 2:return function(g,u){return s.call(l,g,u)};case 3:return function(g,u,x){return s.call(l,g,u,x)}}return function(){return s.apply(l,arguments)}};}),5005:(function(r,v,a){var o=a(857),s=a(7854),l=function(p){return typeof p=="function"?p:void 0};r.exports=function(p,g){return arguments.length<2?l(o[p])||l(s[p]):o[p]&&o[p][g]||s[p]&&s[p][g]};}),1246:(function(r,v,a){var o=a(648),s=a(7497),l=a(5112),p=l("iterator");r.exports=function(g){if(g!=null)return g[p]||g["@@iterator"]||s[o(g)]};}),8554:(function(r,v,a){var o=a(9670),s=a(1246);r.exports=function(l){var p=s(l);if(typeof p!="function")throw TypeError(String(l)+" is not iterable");return o(p.call(l))};}),647:(function(r,v,a){var o=a(7908),s=Math.floor,l="".replace,p=/\$([$&'`]|\d\d?|<[^>]*>)/g,g=/\$([$&'`]|\d\d?)/g;r.exports=function(u,x,M,A,I,k){var F=M+u.length,Y=A.length,D=g;return I!==void 0&&(I=o(I),D=p),l.call(k,D,function(j,H){var J;switch(H.charAt(0)){case "$":return "$";case "&":return u;case "`":return x.slice(0,M);case "'":return x.slice(F);case "<":J=I[H.slice(1,-1)];break;default:var z=+H;if(z===0)return j;if(z>Y){var B=s(z/10);return B===0?j:B<=Y?A[B-1]===void 0?H.charAt(1):A[B-1]+H.charAt(1):j}J=A[z-1];}return J===void 0?"":J})};}),7854:(function(r,v,a){var o=function(s){return s&&s.Math==Math&&s};r.exports=o(typeof globalThis=="object"&&globalThis)||o(typeof window=="object"&&window)||o(typeof self=="object"&&self)||o(typeof a.g=="object"&&a.g)||(function(){return this})()||Function("return this")();}),6656:(function(r){var v={}.hasOwnProperty;r.exports=function(a,o){return v.call(a,o)};}),3501:(function(r){r.exports={};}),490:(function(r,v,a){var o=a(5005);r.exports=o("document","documentElement");}),4664:(function(r,v,a){var o=a(9781),s=a(7293),l=a(317);r.exports=!o&&!s(function(){return Object.defineProperty(l("div"),"a",{get:function(){return 7}}).a!=7});}),1179:(function(r){var v=Math.abs,a=Math.pow,o=Math.floor,s=Math.log,l=Math.LN2,p=function(u,x,M){var A=new Array(M),I=M*8-x-1,k=(1<<I)-1,F=k>>1,Y=x===23?a(2,-24)-a(2,-77):0,D=u<0||u===0&&1/u<0?1:0,j=0,H,J,z;for(u=v(u),u!=u||u===1/0?(J=u!=u?1:0,H=k):(H=o(s(u)/l),u*(z=a(2,-H))<1&&(H--,z*=2),H+F>=1?u+=Y/z:u+=Y*a(2,1-F),u*z>=2&&(H++,z/=2),H+F>=k?(J=0,H=k):H+F>=1?(J=(u*z-1)*a(2,x),H=H+F):(J=u*a(2,F-1)*a(2,x),H=0));x>=8;A[j++]=J&255,J/=256,x-=8);for(H=H<<x|J,I+=x;I>0;A[j++]=H&255,H/=256,I-=8);return A[--j]|=D*128,A},g=function(u,x){var M=u.length,A=M*8-x-1,I=(1<<A)-1,k=I>>1,F=A-7,Y=M-1,D=u[Y--],j=D&127,H;for(D>>=7;F>0;j=j*256+u[Y],Y--,F-=8);for(H=j&(1<<-F)-1,j>>=-F,F+=x;F>0;H=H*256+u[Y],Y--,F-=8);if(j===0)j=1-k;else {if(j===I)return H?NaN:D?-1/0:1/0;H=H+a(2,x),j=j-k;}return (D?-1:1)*H*a(2,j-x)};r.exports={pack:p,unpack:g};}),8361:(function(r,v,a){var o=a(7293),s=a(4326),l="".split;r.exports=o(function(){return !Object("z").propertyIsEnumerable(0)})?function(p){return s(p)=="String"?l.call(p,""):Object(p)}:Object;}),9587:(function(r,v,a){var o=a(111),s=a(7674);r.exports=function(l,p,g){var u,x;return s&&typeof(u=p.constructor)=="function"&&u!==g&&o(x=u.prototype)&&x!==g.prototype&&s(l,x),l};}),2788:(function(r,v,a){var o=a(5465),s=Function.toString;typeof o.inspectSource!="function"&&(o.inspectSource=function(l){return s.call(l)}),r.exports=o.inspectSource;}),9909:(function(r,v,a){var o=a(8536),s=a(7854),l=a(111),p=a(8880),g=a(6656),u=a(5465),x=a(6200),M=a(3501),A=s.WeakMap,I,k,F,Y=function(R){return F(R)?k(R):I(R,{})},D=function(R){return function(G){var V;if(!l(G)||(V=k(G)).type!==R)throw TypeError("Incompatible receiver, "+R+" required");return V}};if(o){var j=u.state||(u.state=new A),H=j.get,J=j.has,z=j.set;I=function(R,G){return G.facade=R,z.call(j,R,G),G},k=function(R){return H.call(j,R)||{}},F=function(R){return J.call(j,R)};}else {var B=x("state");M[B]=!0,I=function(R,G){return G.facade=R,p(R,B,G),G},k=function(R){return g(R,B)?R[B]:{}},F=function(R){return g(R,B)};}r.exports={set:I,get:k,has:F,enforce:Y,getterFor:D};}),7659:(function(r,v,a){var o=a(5112),s=a(7497),l=o("iterator"),p=Array.prototype;r.exports=function(g){return g!==void 0&&(s.Array===g||p[l]===g)};}),3157:(function(r,v,a){var o=a(4326);r.exports=Array.isArray||function(l){return o(l)=="Array"};}),4705:(function(r,v,a){var o=a(7293),s=/#|\.prototype\./,l=function(M,A){var I=g[p(M)];return I==x?!0:I==u?!1:typeof A=="function"?o(A):!!A},p=l.normalize=function(M){return String(M).replace(s,".").toLowerCase()},g=l.data={},u=l.NATIVE="N",x=l.POLYFILL="P";r.exports=l;}),111:(function(r){r.exports=function(v){return typeof v=="object"?v!==null:typeof v=="function"};}),1913:(function(r){r.exports=!1;}),7850:(function(r,v,a){var o=a(111),s=a(4326),l=a(5112),p=l("match");r.exports=function(g){var u;return o(g)&&((u=g[p])!==void 0?!!u:s(g)=="RegExp")};}),9212:(function(r,v,a){var o=a(9670);r.exports=function(s){var l=s.return;if(l!==void 0)return o(l.call(s)).value};}),3383:(function(r,v,a){"use strict";var o=a(7293),s=a(9518),l=a(8880),p=a(6656),g=a(5112),u=a(1913),x=g("iterator"),M=!1,A=function(){return this},I,k,F;[].keys&&(F=[].keys(),"next"in F?(k=s(s(F)),k!==Object.prototype&&(I=k)):M=!0);var Y=I==null||o(function(){var D={};return I[x].call(D)!==D});Y&&(I={}),(!u||Y)&&!p(I,x)&&l(I,x,A),r.exports={IteratorPrototype:I,BUGGY_SAFARI_ITERATORS:M};}),7497:(function(r){r.exports={};}),133:(function(r,v,a){var o=a(7293);r.exports=!!Object.getOwnPropertySymbols&&!o(function(){return !String(Symbol())});}),590:(function(r,v,a){var o=a(7293),s=a(5112),l=a(1913),p=s("iterator");r.exports=!o(function(){var g=new URL("b?a=1&b=2&c=3","http://a"),u=g.searchParams,x="";return g.pathname="c%20d",u.forEach(function(M,A){u.delete("b"),x+=A+M;}),l&&!g.toJSON||!u.sort||g.href!=="http://a/c%20d?a=1&c=3"||u.get("c")!=="3"||String(new URLSearchParams("?a=1"))!=="a=1"||!u[p]||new URL("https://a@b").username!=="a"||new URLSearchParams(new URLSearchParams("a=b")).get("a")!=="b"||new URL("http://\u0442\u0435\u0441\u0442").host!=="xn--e1aybc"||new URL("http://a#\u0431").hash!=="#%D0%B1"||x!=="a1c3"||new URL("http://x",void 0).host!=="x"});}),8536:(function(r,v,a){var o=a(7854),s=a(2788),l=o.WeakMap;r.exports=typeof l=="function"&&/native code/.test(s(l));}),1574:(function(r,v,a){"use strict";var o=a(9781),s=a(7293),l=a(1956),p=a(5181),g=a(5296),u=a(7908),x=a(8361),M=Object.assign,A=Object.defineProperty;r.exports=!M||s(function(){if(o&&M({b:1},M(A({},"a",{enumerable:!0,get:function(){A(this,"b",{value:3,enumerable:!1});}}),{b:2})).b!==1)return !0;var I={},k={},F=Symbol(),Y="abcdefghijklmnopqrst";return I[F]=7,Y.split("").forEach(function(D){k[D]=D;}),M({},I)[F]!=7||l(M({},k)).join("")!=Y})?function(k,F){for(var Y=u(k),D=arguments.length,j=1,H=p.f,J=g.f;D>j;)for(var z=x(arguments[j++]),B=H?l(z).concat(H(z)):l(z),R=B.length,G=0,V;R>G;)V=B[G++],(!o||J.call(z,V))&&(Y[V]=z[V]);return Y}:M;}),30:(function(r,v,a){var o=a(9670),s=a(6048),l=a(748),p=a(3501),g=a(490),u=a(317),x=a(6200),M=">",A="<",I="prototype",k="script",F=x("IE_PROTO"),Y=function(){},D=function(B){return A+k+M+B+A+"/"+k+M},j=function(B){B.write(D("")),B.close();var R=B.parentWindow.Object;return B=null,R},H=function(){var B=u("iframe"),R="java"+k+":",G;return B.style.display="none",g.appendChild(B),B.src=String(R),G=B.contentWindow.document,G.open(),G.write(D("document.F=Object")),G.close(),G.F},J,z=function(){try{J=document.domain&&new ActiveXObject("htmlfile");}catch(R){}z=J?j(J):H();for(var B=l.length;B--;)delete z[I][l[B]];return z()};p[F]=!0,r.exports=Object.create||function(R,G){var V;return R!==null?(Y[I]=o(R),V=new Y,Y[I]=null,V[F]=R):V=z(),G===void 0?V:s(V,G)};}),6048:(function(r,v,a){var o=a(9781),s=a(3070),l=a(9670),p=a(1956);r.exports=o?Object.defineProperties:function(u,x){l(u);for(var M=p(x),A=M.length,I=0,k;A>I;)s.f(u,k=M[I++],x[k]);return u};}),3070:(function(r,v,a){var o=a(9781),s=a(4664),l=a(9670),p=a(7593),g=Object.defineProperty;v.f=o?g:function(x,M,A){if(l(x),M=p(M,!0),l(A),s)try{return g(x,M,A)}catch(I){}if("get"in A||"set"in A)throw TypeError("Accessors not supported");return "value"in A&&(x[M]=A.value),x};}),1236:(function(r,v,a){var o=a(9781),s=a(5296),l=a(9114),p=a(5656),g=a(7593),u=a(6656),x=a(4664),M=Object.getOwnPropertyDescriptor;v.f=o?M:function(I,k){if(I=p(I),k=g(k,!0),x)try{return M(I,k)}catch(F){}if(u(I,k))return l(!s.f.call(I,k),I[k])};}),8006:(function(r,v,a){var o=a(6324),s=a(748),l=s.concat("length","prototype");v.f=Object.getOwnPropertyNames||function(g){return o(g,l)};}),5181:(function(r,v){v.f=Object.getOwnPropertySymbols;}),9518:(function(r,v,a){var o=a(6656),s=a(7908),l=a(6200),p=a(8544),g=l("IE_PROTO"),u=Object.prototype;r.exports=p?Object.getPrototypeOf:function(x){return x=s(x),o(x,g)?x[g]:typeof x.constructor=="function"&&x instanceof x.constructor?x.constructor.prototype:x instanceof Object?u:null};}),6324:(function(r,v,a){var o=a(6656),s=a(5656),l=a(1318).indexOf,p=a(3501);r.exports=function(g,u){var x=s(g),M=0,A=[],I;for(I in x)!o(p,I)&&o(x,I)&&A.push(I);for(;u.length>M;)o(x,I=u[M++])&&(~l(A,I)||A.push(I));return A};}),1956:(function(r,v,a){var o=a(6324),s=a(748);r.exports=Object.keys||function(p){return o(p,s)};}),5296:(function(r,v){"use strict";var a={}.propertyIsEnumerable,o=Object.getOwnPropertyDescriptor,s=o&&!a.call({1:2},1);v.f=s?function(p){var g=o(this,p);return !!g&&g.enumerable}:a;}),7674:(function(r,v,a){var o=a(9670),s=a(6077);r.exports=Object.setPrototypeOf||("__proto__"in{}?(function(){var l=!1,p={},g;try{g=Object.getOwnPropertyDescriptor(Object.prototype,"__proto__").set,g.call(p,[]),l=p instanceof Array;}catch(u){}return function(x,M){return o(x),s(M),l?g.call(x,M):x.__proto__=M,x}})():void 0);}),288:(function(r,v,a){"use strict";var o=a(1694),s=a(648);r.exports=o?{}.toString:function(){return "[object "+s(this)+"]"};}),3887:(function(r,v,a){var o=a(5005),s=a(8006),l=a(5181),p=a(9670);r.exports=o("Reflect","ownKeys")||function(u){var x=s.f(p(u)),M=l.f;return M?x.concat(M(u)):x};}),857:(function(r,v,a){var o=a(7854);r.exports=o;}),2248:(function(r,v,a){var o=a(1320);r.exports=function(s,l,p){for(var g in l)o(s,g,l[g],p);return s};}),1320:(function(r,v,a){var o=a(7854),s=a(8880),l=a(6656),p=a(3505),g=a(2788),u=a(9909),x=u.get,M=u.enforce,A=String(String).split("String");(r.exports=function(I,k,F,Y){var D=Y?!!Y.unsafe:!1,j=Y?!!Y.enumerable:!1,H=Y?!!Y.noTargetGet:!1,J;if(typeof F=="function"&&(typeof k=="string"&&!l(F,"name")&&s(F,"name",k),J=M(F),J.source||(J.source=A.join(typeof k=="string"?k:""))),I===o){j?I[k]=F:p(k,F);return}else D?!H&&I[k]&&(j=!0):delete I[k];j?I[k]=F:s(I,k,F);})(Function.prototype,"toString",function(){return typeof this=="function"&&x(this).source||g(this)});}),7651:(function(r,v,a){var o=a(4326),s=a(2261);r.exports=function(l,p){var g=l.exec;if(typeof g=="function"){var u=g.call(l,p);if(typeof u!="object")throw TypeError("RegExp exec method returned something other than an Object or null");return u}if(o(l)!=="RegExp")throw TypeError("RegExp#exec called on incompatible receiver");return s.call(l,p)};}),2261:(function(r,v,a){"use strict";var o=a(7066),s=a(2999),l=RegExp.prototype.exec,p=String.prototype.replace,g=l,u=(function(){var I=/a/,k=/b*/g;return l.call(I,"a"),l.call(k,"a"),I.lastIndex!==0||k.lastIndex!==0})(),x=s.UNSUPPORTED_Y||s.BROKEN_CARET,M=/()??/.exec("")[1]!==void 0,A=u||M||x;A&&(g=function(k){var F=this,Y,D,j,H,J=x&&F.sticky,z=o.call(F),B=F.source,R=0,G=k;return J&&(z=z.replace("y",""),z.indexOf("g")===-1&&(z+="g"),G=String(k).slice(F.lastIndex),F.lastIndex>0&&(!F.multiline||F.multiline&&k[F.lastIndex-1]!==`
`)&&(B="(?: "+B+")",G=" "+G,R++),D=new RegExp("^(?:"+B+")",z)),M&&(D=new RegExp("^"+B+"$(?!\\s)",z)),u&&(Y=F.lastIndex),j=l.call(J?D:F,G),J?j?(j.input=j.input.slice(R),j[0]=j[0].slice(R),j.index=F.lastIndex,F.lastIndex+=j[0].length):F.lastIndex=0:u&&j&&(F.lastIndex=F.global?j.index+j[0].length:Y),M&&j&&j.length>1&&p.call(j[0],D,function(){for(H=1;H<arguments.length-2;H++)arguments[H]===void 0&&(j[H]=void 0);}),j}),r.exports=g;}),7066:(function(r,v,a){"use strict";var o=a(9670);r.exports=function(){var s=o(this),l="";return s.global&&(l+="g"),s.ignoreCase&&(l+="i"),s.multiline&&(l+="m"),s.dotAll&&(l+="s"),s.unicode&&(l+="u"),s.sticky&&(l+="y"),l};}),2999:(function(r,v,a){"use strict";var o=a(7293);function s(l,p){return RegExp(l,p)}v.UNSUPPORTED_Y=o(function(){var l=s("a","y");return l.lastIndex=2,l.exec("abcd")!=null}),v.BROKEN_CARET=o(function(){var l=s("^r","gy");return l.lastIndex=2,l.exec("str")!=null});}),4488:(function(r){r.exports=function(v){if(v==null)throw TypeError("Can't call method on "+v);return v};}),3505:(function(r,v,a){var o=a(7854),s=a(8880);r.exports=function(l,p){try{s(o,l,p);}catch(g){o[l]=p;}return p};}),6340:(function(r,v,a){"use strict";var o=a(5005),s=a(3070),l=a(5112),p=a(9781),g=l("species");r.exports=function(u){var x=o(u),M=s.f;p&&x&&!x[g]&&M(x,g,{configurable:!0,get:function(){return this}});};}),8003:(function(r,v,a){var o=a(3070).f,s=a(6656),l=a(5112),p=l("toStringTag");r.exports=function(g,u,x){g&&!s(g=x?g:g.prototype,p)&&o(g,p,{configurable:!0,value:u});};}),6200:(function(r,v,a){var o=a(2309),s=a(9711),l=o("keys");r.exports=function(p){return l[p]||(l[p]=s(p))};}),5465:(function(r,v,a){var o=a(7854),s=a(3505),l="__core-js_shared__",p=o[l]||s(l,{});r.exports=p;}),2309:(function(r,v,a){var o=a(1913),s=a(5465);(r.exports=function(l,p){return s[l]||(s[l]=p!==void 0?p:{})})("versions",[]).push({version:"3.9.0",mode:o?"pure":"global",copyright:"\xA9 2021 Denis Pushkarev (zloirock.ru)"});}),6707:(function(r,v,a){var o=a(9670),s=a(3099),l=a(5112),p=l("species");r.exports=function(g,u){var x=o(g).constructor,M;return x===void 0||(M=o(x)[p])==null?u:s(M)};}),8710:(function(r,v,a){var o=a(9958),s=a(4488),l=function(p){return function(g,u){var x=String(s(g)),M=o(u),A=x.length,I,k;return M<0||M>=A?p?"":void 0:(I=x.charCodeAt(M),I<55296||I>56319||M+1===A||(k=x.charCodeAt(M+1))<56320||k>57343?p?x.charAt(M):I:p?x.slice(M,M+2):(I-55296<<10)+(k-56320)+65536)}};r.exports={codeAt:l(!1),charAt:l(!0)};}),3197:(function(r){"use strict";var v=2147483647,a=36,o=1,s=26,l=38,p=700,g=72,u=128,x="-",M=/[^\0-\u007E]/,A=/[.\u3002\uFF0E\uFF61]/g,I="Overflow: input needs wider integers to process",k=a-o,F=Math.floor,Y=String.fromCharCode,D=function(z){for(var B=[],R=0,G=z.length;R<G;){var V=z.charCodeAt(R++);if(V>=55296&&V<=56319&&R<G){var $=z.charCodeAt(R++);($&64512)==56320?B.push(((V&1023)<<10)+($&1023)+65536):(B.push(V),R--);}else B.push(V);}return B},j=function(z){return z+22+75*(z<26)},H=function(z,B,R){var G=0;for(z=R?F(z/p):z>>1,z+=F(z/B);z>k*s>>1;G+=a)z=F(z/k);return F(G+(k+1)*z/(z+l))},J=function(z){var B=[];z=D(z);var R=z.length,G=u,V=0,$=g,q,oe;for(q=0;q<z.length;q++)oe=z[q],oe<128&&B.push(Y(oe));var ie=B.length,re=ie;for(ie&&B.push(x);re<R;){var ce=v;for(q=0;q<z.length;q++)oe=z[q],oe>=G&&oe<ce&&(ce=oe);var Te=re+1;if(ce-G>F((v-V)/Te))throw RangeError(I);for(V+=(ce-G)*Te,G=ce,q=0;q<z.length;q++){if(oe=z[q],oe<G&&++V>v)throw RangeError(I);if(oe==G){for(var De=V,we=a;;we+=a){var Ue=we<=$?o:we>=$+s?s:we-$;if(De<Ue)break;var Le=De-Ue,Be=a-Ue;B.push(Y(j(Ue+Le%Be))),De=F(Le/Be);}B.push(Y(j(De))),$=H(V,Te,re==ie),V=0,++re;}}++V,++G;}return B.join("")};r.exports=function(z){var B=[],R=z.toLowerCase().replace(A,".").split("."),G,V;for(G=0;G<R.length;G++)V=R[G],B.push(M.test(V)?"xn--"+J(V):V);return B.join(".")};}),6091:(function(r,v,a){var o=a(7293),s=a(1361),l="\u200B\x85\u180E";r.exports=function(p){return o(function(){return !!s[p]()||l[p]()!=l||s[p].name!==p})};}),3111:(function(r,v,a){var o=a(4488),s=a(1361),l="["+s+"]",p=RegExp("^"+l+l+"*"),g=RegExp(l+l+"*$"),u=function(x){return function(M){var A=String(o(M));return x&1&&(A=A.replace(p,"")),x&2&&(A=A.replace(g,"")),A}};r.exports={start:u(1),end:u(2),trim:u(3)};}),1400:(function(r,v,a){var o=a(9958),s=Math.max,l=Math.min;r.exports=function(p,g){var u=o(p);return u<0?s(u+g,0):l(u,g)};}),7067:(function(r,v,a){var o=a(9958),s=a(7466);r.exports=function(l){if(l===void 0)return 0;var p=o(l),g=s(p);if(p!==g)throw RangeError("Wrong length or index");return g};}),5656:(function(r,v,a){var o=a(8361),s=a(4488);r.exports=function(l){return o(s(l))};}),9958:(function(r){var v=Math.ceil,a=Math.floor;r.exports=function(o){return isNaN(o=+o)?0:(o>0?a:v)(o)};}),7466:(function(r,v,a){var o=a(9958),s=Math.min;r.exports=function(l){return l>0?s(o(l),9007199254740991):0};}),7908:(function(r,v,a){var o=a(4488);r.exports=function(s){return Object(o(s))};}),4590:(function(r,v,a){var o=a(3002);r.exports=function(s,l){var p=o(s);if(p%l)throw RangeError("Wrong offset");return p};}),3002:(function(r,v,a){var o=a(9958);r.exports=function(s){var l=o(s);if(l<0)throw RangeError("The argument can't be less than 0");return l};}),7593:(function(r,v,a){var o=a(111);r.exports=function(s,l){if(!o(s))return s;var p,g;if(l&&typeof(p=s.toString)=="function"&&!o(g=p.call(s))||typeof(p=s.valueOf)=="function"&&!o(g=p.call(s))||!l&&typeof(p=s.toString)=="function"&&!o(g=p.call(s)))return g;throw TypeError("Can't convert object to primitive value")};}),1694:(function(r,v,a){var o=a(5112),s=o("toStringTag"),l={};l[s]="z",r.exports=String(l)==="[object z]";}),9843:(function(r,v,a){"use strict";var o=a(2109),s=a(7854),l=a(9781),p=a(3832),g=a(260),u=a(3331),x=a(5787),M=a(9114),A=a(8880),I=a(7466),k=a(7067),F=a(4590),Y=a(7593),D=a(6656),j=a(648),H=a(111),J=a(30),z=a(7674),B=a(8006).f,R=a(7321),G=a(2092).forEach,V=a(6340),$=a(3070),q=a(1236),oe=a(9909),ie=a(9587),re=oe.get,ce=oe.set,Te=$.f,De=q.f,we=Math.round,Ue=s.RangeError,Le=u.ArrayBuffer,Be=u.DataView,be=g.NATIVE_ARRAY_BUFFER_VIEWS,Fe=g.TYPED_ARRAY_TAG,Pe=g.TypedArray,Oe=g.TypedArrayPrototype,_e=g.aTypedArrayConstructor,dt=g.isTypedArray,$e="BYTES_PER_ELEMENT",Je="Wrong length",ye=function(ae,Z){for(var ne=0,fe=Z.length,He=new(_e(ae))(fe);fe>ne;)He[ne]=Z[ne++];return He},le=function(ae,Z){Te(ae,Z,{get:function(){return re(this)[Z]}});},ue=function(ae){var Z;return ae instanceof Le||(Z=j(ae))=="ArrayBuffer"||Z=="SharedArrayBuffer"},he=function(ae,Z){return dt(ae)&&typeof Z!="symbol"&&Z in ae&&String(+Z)==String(Z)},de=function(Z,ne){return he(Z,ne=Y(ne,!0))?M(2,Z[ne]):De(Z,ne)},xe=function(Z,ne,fe){return he(Z,ne=Y(ne,!0))&&H(fe)&&D(fe,"value")&&!D(fe,"get")&&!D(fe,"set")&&!fe.configurable&&(!D(fe,"writable")||fe.writable)&&(!D(fe,"enumerable")||fe.enumerable)?(Z[ne]=fe.value,Z):Te(Z,ne,fe)};l?(be||(q.f=de,$.f=xe,le(Oe,"buffer"),le(Oe,"byteOffset"),le(Oe,"byteLength"),le(Oe,"length")),o({target:"Object",stat:!0,forced:!be},{getOwnPropertyDescriptor:de,defineProperty:xe}),r.exports=function(ae,Z,ne){var fe=ae.match(/\d+$/)[0]/8,He=ae+(ne?"Clamped":"")+"Array",Ze="get"+ae,ct="set"+ae,tt=s[He],Re=tt,Ae=Re&&Re.prototype,Vt={},bt=function(Ke,ze){var We=re(Ke);return We.view[Ze](ze*fe+We.byteOffset,!0)},ha=function(Ke,ze,We){var ht=re(Ke);ne&&(We=(We=we(We))<0?0:We>255?255:We&255),ht.view[ct](ze*fe+ht.byteOffset,We,!0);},ga=function(Ke,ze){Te(Ke,ze,{get:function(){return bt(this,ze)},set:function(We){return ha(this,ze,We)},enumerable:!0});};be?p&&(Re=Z(function(Ke,ze,We,ht){return x(Ke,Re,He),ie((function(){return H(ze)?ue(ze)?ht!==void 0?new tt(ze,F(We,fe),ht):We!==void 0?new tt(ze,F(We,fe)):new tt(ze):dt(ze)?ye(Re,ze):R.call(Re,ze):new tt(k(ze))})(),Ke,Re)}),z&&z(Re,Pe),G(B(tt),function(Ke){Ke in Re||A(Re,Ke,tt[Ke]);}),Re.prototype=Ae):(Re=Z(function(Ke,ze,We,ht){x(Ke,Re,He);var Lt=0,xt=0,_t,st,ve;if(!H(ze))ve=k(ze),st=ve*fe,_t=new Le(st);else if(ue(ze)){_t=ze,xt=F(We,fe);var ta=ze.byteLength;if(ht===void 0){if(ta%fe||(st=ta-xt,st<0))throw Ue(Je)}else if(st=I(ht)*fe,st+xt>ta)throw Ue(Je);ve=st/fe;}else return dt(ze)?ye(Re,ze):R.call(Re,ze);for(ce(Ke,{buffer:_t,byteOffset:xt,byteLength:st,length:ve,view:new Be(_t)});Lt<ve;)ga(Ke,Lt++);}),z&&z(Re,Pe),Ae=Re.prototype=J(Oe)),Ae.constructor!==Re&&A(Ae,"constructor",Re),Fe&&A(Ae,Fe,He),Vt[He]=Re,o({global:!0,forced:Re!=tt,sham:!be},Vt),$e in Re||A(Re,$e,fe),$e in Ae||A(Ae,$e,fe),V(He);}):r.exports=function(){};}),3832:(function(r,v,a){var o=a(7854),s=a(7293),l=a(7072),p=a(260).NATIVE_ARRAY_BUFFER_VIEWS,g=o.ArrayBuffer,u=o.Int8Array;r.exports=!p||!s(function(){u(1);})||!s(function(){new u(-1);})||!l(function(x){new u,new u(null),new u(1.5),new u(x);},!0)||s(function(){return new u(new g(2),1,void 0).length!==1});}),3074:(function(r,v,a){var o=a(260).aTypedArrayConstructor,s=a(6707);r.exports=function(l,p){for(var g=s(l,l.constructor),u=0,x=p.length,M=new(o(g))(x);x>u;)M[u]=p[u++];return M};}),7321:(function(r,v,a){var o=a(7908),s=a(7466),l=a(1246),p=a(7659),g=a(9974),u=a(260).aTypedArrayConstructor;r.exports=function(M){var A=o(M),I=arguments.length,k=I>1?arguments[1]:void 0,F=k!==void 0,Y=l(A),D,j,H,J,z,B;if(Y!=null&&!p(Y))for(z=Y.call(A),B=z.next,A=[];!(J=B.call(z)).done;)A.push(J.value);for(F&&I>2&&(k=g(k,arguments[2],2)),j=s(A.length),H=new(u(this))(j),D=0;j>D;D++)H[D]=F?k(A[D],D):A[D];return H};}),9711:(function(r){var v=0,a=Math.random();r.exports=function(o){return "Symbol("+String(o===void 0?"":o)+")_"+(++v+a).toString(36)};}),3307:(function(r,v,a){var o=a(133);r.exports=o&&!Symbol.sham&&typeof Symbol.iterator=="symbol";}),5112:(function(r,v,a){var o=a(7854),s=a(2309),l=a(6656),p=a(9711),g=a(133),u=a(3307),x=s("wks"),M=o.Symbol,A=u?M:M&&M.withoutSetter||p;r.exports=function(I){return l(x,I)||(g&&l(M,I)?x[I]=M[I]:x[I]=A("Symbol."+I)),x[I]};}),1361:(function(r){r.exports=`	
\v\f\r \xA0\u1680\u2000\u2001\u2002\u2003\u2004\u2005\u2006\u2007\u2008\u2009\u200A\u202F\u205F\u3000\u2028\u2029\uFEFF`;}),8264:(function(r,v,a){"use strict";var o=a(2109),s=a(7854),l=a(3331),p=a(6340),g="ArrayBuffer",u=l[g],x=s[g];o({global:!0,forced:x!==u},{ArrayBuffer:u}),p(g);}),2222:(function(r,v,a){"use strict";var o=a(2109),s=a(7293),l=a(3157),p=a(111),g=a(7908),u=a(7466),x=a(6135),M=a(5417),A=a(1194),I=a(5112),k=a(7392),F=I("isConcatSpreadable"),Y=9007199254740991,D="Maximum allowed index exceeded",j=k>=51||!s(function(){var B=[];return B[F]=!1,B.concat()[0]!==B}),H=A("concat"),J=function(B){if(!p(B))return !1;var R=B[F];return R!==void 0?!!R:l(B)},z=!j||!H;o({target:"Array",proto:!0,forced:z},{concat:function(R){var G=g(this),V=M(G,0),$=0,q,oe,ie,re,ce;for(q=-1,ie=arguments.length;q<ie;q++)if(ce=q===-1?G:arguments[q],J(ce)){if(re=u(ce.length),$+re>Y)throw TypeError(D);for(oe=0;oe<re;oe++,$++)oe in ce&&x(V,$,ce[oe]);}else {if($>=Y)throw TypeError(D);x(V,$++,ce);}return V.length=$,V}});}),7327:(function(r,v,a){"use strict";var o=a(2109),s=a(2092).filter,l=a(1194),p=l("filter");o({target:"Array",proto:!0,forced:!p},{filter:function(u){return s(this,u,arguments.length>1?arguments[1]:void 0)}});}),2772:(function(r,v,a){"use strict";var o=a(2109),s=a(1318).indexOf,l=a(9341),p=[].indexOf,g=!!p&&1/[1].indexOf(1,-0)<0,u=l("indexOf");o({target:"Array",proto:!0,forced:g||!u},{indexOf:function(M){return g?p.apply(this,arguments)||0:s(this,M,arguments.length>1?arguments[1]:void 0)}});}),6992:(function(r,v,a){"use strict";var o=a(5656),s=a(1223),l=a(7497),p=a(9909),g=a(654),u="Array Iterator",x=p.set,M=p.getterFor(u);r.exports=g(Array,"Array",function(A,I){x(this,{type:u,target:o(A),index:0,kind:I});},function(){var A=M(this),I=A.target,k=A.kind,F=A.index++;return !I||F>=I.length?(A.target=void 0,{value:void 0,done:!0}):k=="keys"?{value:F,done:!1}:k=="values"?{value:I[F],done:!1}:{value:[F,I[F]],done:!1}},"values"),l.Arguments=l.Array,s("keys"),s("values"),s("entries");}),1249:(function(r,v,a){"use strict";var o=a(2109),s=a(2092).map,l=a(1194),p=l("map");o({target:"Array",proto:!0,forced:!p},{map:function(u){return s(this,u,arguments.length>1?arguments[1]:void 0)}});}),7042:(function(r,v,a){"use strict";var o=a(2109),s=a(111),l=a(3157),p=a(1400),g=a(7466),u=a(5656),x=a(6135),M=a(5112),A=a(1194),I=A("slice"),k=M("species"),F=[].slice,Y=Math.max;o({target:"Array",proto:!0,forced:!I},{slice:function(j,H){var J=u(this),z=g(J.length),B=p(j,z),R=p(H===void 0?z:H,z),G,V,$;if(l(J)&&(G=J.constructor,typeof G=="function"&&(G===Array||l(G.prototype))?G=void 0:s(G)&&(G=G[k],G===null&&(G=void 0)),G===Array||G===void 0))return F.call(J,B,R);for(V=new(G===void 0?Array:G)(Y(R-B,0)),$=0;B<R;B++,$++)B in J&&x(V,$,J[B]);return V.length=$,V}});}),561:(function(r,v,a){"use strict";var o=a(2109),s=a(1400),l=a(9958),p=a(7466),g=a(7908),u=a(5417),x=a(6135),M=a(1194),A=M("splice"),I=Math.max,k=Math.min,F=9007199254740991,Y="Maximum allowed length exceeded";o({target:"Array",proto:!0,forced:!A},{splice:function(j,H){var J=g(this),z=p(J.length),B=s(j,z),R=arguments.length,G,V,$,q,oe,ie;if(R===0?G=V=0:R===1?(G=0,V=z-B):(G=R-2,V=k(I(l(H),0),z-B)),z+G-V>F)throw TypeError(Y);for($=u(J,V),q=0;q<V;q++)oe=B+q,oe in J&&x($,q,J[oe]);if($.length=V,G<V){for(q=B;q<z-V;q++)oe=q+V,ie=q+G,oe in J?J[ie]=J[oe]:delete J[ie];for(q=z;q>z-V+G;q--)delete J[q-1];}else if(G>V)for(q=z-V;q>B;q--)oe=q+V-1,ie=q+G-1,oe in J?J[ie]=J[oe]:delete J[ie];for(q=0;q<G;q++)J[q+B]=arguments[q+2];return J.length=z-V+G,$}});}),8309:(function(r,v,a){var o=a(9781),s=a(3070).f,l=Function.prototype,p=l.toString,g=/^\s*function ([^ (]*)/,u="name";o&&!(u in l)&&s(l,u,{configurable:!0,get:function(){try{return p.call(this).match(g)[1]}catch(x){return ""}}});}),489:(function(r,v,a){var o=a(2109),s=a(7293),l=a(7908),p=a(9518),g=a(8544),u=s(function(){p(1);});o({target:"Object",stat:!0,forced:u,sham:!g},{getPrototypeOf:function(M){return p(l(M))}});}),1539:(function(r,v,a){var o=a(1694),s=a(1320),l=a(288);o||s(Object.prototype,"toString",l,{unsafe:!0});}),4916:(function(r,v,a){"use strict";var o=a(2109),s=a(2261);o({target:"RegExp",proto:!0,forced:/./.exec!==s},{exec:s});}),9714:(function(r,v,a){"use strict";var o=a(1320),s=a(9670),l=a(7293),p=a(7066),g="toString",u=RegExp.prototype,x=u[g],M=l(function(){return x.call({source:"a",flags:"b"})!="/a/b"}),A=x.name!=g;(M||A)&&o(RegExp.prototype,g,function(){var k=s(this),F=String(k.source),Y=k.flags,D=String(Y===void 0&&k instanceof RegExp&&!("flags"in u)?p.call(k):Y);return "/"+F+"/"+D},{unsafe:!0});}),8783:(function(r,v,a){"use strict";var o=a(8710).charAt,s=a(9909),l=a(654),p="String Iterator",g=s.set,u=s.getterFor(p);l(String,"String",function(x){g(this,{type:p,string:String(x),index:0});},function(){var M=u(this),A=M.string,I=M.index,k;return I>=A.length?{value:void 0,done:!0}:(k=o(A,I),M.index+=k.length,{value:k,done:!1})});}),4723:(function(r,v,a){"use strict";var o=a(7007),s=a(9670),l=a(7466),p=a(4488),g=a(1530),u=a(7651);o("match",1,function(x,M,A){return [function(k){var F=p(this),Y=k?.[x];return Y!==void 0?Y.call(k,F):new RegExp(k)[x](String(F))},function(I){var k=A(M,I,this);if(k.done)return k.value;var F=s(I),Y=String(this);if(!F.global)return u(F,Y);var D=F.unicode;F.lastIndex=0;for(var j=[],H=0,J;(J=u(F,Y))!==null;){var z=String(J[0]);j[H]=z,z===""&&(F.lastIndex=g(Y,l(F.lastIndex),D)),H++;}return H===0?null:j}]});}),5306:(function(r,v,a){"use strict";var o=a(7007),s=a(9670),l=a(7466),p=a(9958),g=a(4488),u=a(1530),x=a(647),M=a(7651),A=Math.max,I=Math.min,k=function(F){return F===void 0?F:String(F)};o("replace",2,function(F,Y,D,j){var H=j.REGEXP_REPLACE_SUBSTITUTES_UNDEFINED_CAPTURE,J=j.REPLACE_KEEPS_$0,z=H?"$":"$0";return [function(R,G){var V=g(this),$=R?.[F];return $!==void 0?$.call(R,V,G):Y.call(String(V),R,G)},function(B,R){if(!H&&J||typeof R=="string"&&R.indexOf(z)===-1){var G=D(Y,B,this,R);if(G.done)return G.value}var V=s(B),$=String(this),q=typeof R=="function";q||(R=String(R));var oe=V.global;if(oe){var ie=V.unicode;V.lastIndex=0;}for(var re=[];;){var ce=M(V,$);if(ce===null||(re.push(ce),!oe))break;var Te=String(ce[0]);Te===""&&(V.lastIndex=u($,l(V.lastIndex),ie));}for(var De="",we=0,Ue=0;Ue<re.length;Ue++){ce=re[Ue];for(var Le=String(ce[0]),Be=A(I(p(ce.index),$.length),0),be=[],Fe=1;Fe<ce.length;Fe++)be.push(k(ce[Fe]));var Pe=ce.groups;if(q){var Oe=[Le].concat(be,Be,$);Pe!==void 0&&Oe.push(Pe);var _e=String(R.apply(void 0,Oe));}else _e=x(Le,$,Be,be,Pe,R);Be>=we&&(De+=$.slice(we,Be)+_e,we=Be+Le.length);}return De+$.slice(we)}]});}),3123:(function(r,v,a){"use strict";var o=a(7007),s=a(7850),l=a(9670),p=a(4488),g=a(6707),u=a(1530),x=a(7466),M=a(7651),A=a(2261),I=a(7293),k=[].push,F=Math.min,Y=4294967295,D=!I(function(){return !RegExp(Y,"y")});o("split",2,function(j,H,J){var z;return "abbc".split(/(b)*/)[1]=="c"||"test".split(/(?:)/,-1).length!=4||"ab".split(/(?:ab)*/).length!=2||".".split(/(.?)(.?)/).length!=4||".".split(/()()/).length>1||"".split(/.?/).length?z=function(B,R){var G=String(p(this)),V=R===void 0?Y:R>>>0;if(V===0)return [];if(B===void 0)return [G];if(!s(B))return H.call(G,B,V);for(var $=[],q=(B.ignoreCase?"i":"")+(B.multiline?"m":"")+(B.unicode?"u":"")+(B.sticky?"y":""),oe=0,ie=new RegExp(B.source,q+"g"),re,ce,Te;(re=A.call(ie,G))&&(ce=ie.lastIndex,!(ce>oe&&($.push(G.slice(oe,re.index)),re.length>1&&re.index<G.length&&k.apply($,re.slice(1)),Te=re[0].length,oe=ce,$.length>=V)));)ie.lastIndex===re.index&&ie.lastIndex++;return oe===G.length?(Te||!ie.test(""))&&$.push(""):$.push(G.slice(oe)),$.length>V?$.slice(0,V):$}:"0".split(void 0,0).length?z=function(B,R){return B===void 0&&R===0?[]:H.call(this,B,R)}:z=H,[function(R,G){var V=p(this),$=R?.[j];return $!==void 0?$.call(R,V,G):z.call(String(V),R,G)},function(B,R){var G=J(z,B,this,R,z!==H);if(G.done)return G.value;var V=l(B),$=String(this),q=g(V,RegExp),oe=V.unicode,ie=(V.ignoreCase?"i":"")+(V.multiline?"m":"")+(V.unicode?"u":"")+(D?"y":"g"),re=new q(D?V:"^(?:"+V.source+")",ie),ce=R===void 0?Y:R>>>0;if(ce===0)return [];if($.length===0)return M(re,$)===null?[$]:[];for(var Te=0,De=0,we=[];De<$.length;){re.lastIndex=D?De:0;var Ue=M(re,D?$:$.slice(De)),Le;if(Ue===null||(Le=F(x(re.lastIndex+(D?0:De)),$.length))===Te)De=u($,De,oe);else {if(we.push($.slice(Te,De)),we.length===ce)return we;for(var Be=1;Be<=Ue.length-1;Be++)if(we.push(Ue[Be]),we.length===ce)return we;De=Te=Le;}}return we.push($.slice(Te)),we}]},!D);}),3210:(function(r,v,a){"use strict";var o=a(2109),s=a(3111).trim,l=a(6091);o({target:"String",proto:!0,forced:l("trim")},{trim:function(){return s(this)}});}),2990:(function(r,v,a){"use strict";var o=a(260),s=a(1048),l=o.aTypedArray,p=o.exportTypedArrayMethod;p("copyWithin",function(u,x){return s.call(l(this),u,x,arguments.length>2?arguments[2]:void 0)});}),8927:(function(r,v,a){"use strict";var o=a(260),s=a(2092).every,l=o.aTypedArray,p=o.exportTypedArrayMethod;p("every",function(u){return s(l(this),u,arguments.length>1?arguments[1]:void 0)});}),3105:(function(r,v,a){"use strict";var o=a(260),s=a(1285),l=o.aTypedArray,p=o.exportTypedArrayMethod;p("fill",function(u){return s.apply(l(this),arguments)});}),5035:(function(r,v,a){"use strict";var o=a(260),s=a(2092).filter,l=a(3074),p=o.aTypedArray,g=o.exportTypedArrayMethod;g("filter",function(x){var M=s(p(this),x,arguments.length>1?arguments[1]:void 0);return l(this,M)});}),7174:(function(r,v,a){"use strict";var o=a(260),s=a(2092).findIndex,l=o.aTypedArray,p=o.exportTypedArrayMethod;p("findIndex",function(u){return s(l(this),u,arguments.length>1?arguments[1]:void 0)});}),4345:(function(r,v,a){"use strict";var o=a(260),s=a(2092).find,l=o.aTypedArray,p=o.exportTypedArrayMethod;p("find",function(u){return s(l(this),u,arguments.length>1?arguments[1]:void 0)});}),2846:(function(r,v,a){"use strict";var o=a(260),s=a(2092).forEach,l=o.aTypedArray,p=o.exportTypedArrayMethod;p("forEach",function(u){s(l(this),u,arguments.length>1?arguments[1]:void 0);});}),4731:(function(r,v,a){"use strict";var o=a(260),s=a(1318).includes,l=o.aTypedArray,p=o.exportTypedArrayMethod;p("includes",function(u){return s(l(this),u,arguments.length>1?arguments[1]:void 0)});}),7209:(function(r,v,a){"use strict";var o=a(260),s=a(1318).indexOf,l=o.aTypedArray,p=o.exportTypedArrayMethod;p("indexOf",function(u){return s(l(this),u,arguments.length>1?arguments[1]:void 0)});}),6319:(function(r,v,a){"use strict";var o=a(7854),s=a(260),l=a(6992),p=a(5112),g=p("iterator"),u=o.Uint8Array,x=l.values,M=l.keys,A=l.entries,I=s.aTypedArray,k=s.exportTypedArrayMethod,F=u&&u.prototype[g],Y=!!F&&(F.name=="values"||F.name==null),D=function(){return x.call(I(this))};k("entries",function(){return A.call(I(this))}),k("keys",function(){return M.call(I(this))}),k("values",D,!Y),k(g,D,!Y);}),8867:(function(r,v,a){"use strict";var o=a(260),s=o.aTypedArray,l=o.exportTypedArrayMethod,p=[].join;l("join",function(u){return p.apply(s(this),arguments)});}),7789:(function(r,v,a){"use strict";var o=a(260),s=a(6583),l=o.aTypedArray,p=o.exportTypedArrayMethod;p("lastIndexOf",function(u){return s.apply(l(this),arguments)});}),3739:(function(r,v,a){"use strict";var o=a(260),s=a(2092).map,l=a(6707),p=o.aTypedArray,g=o.aTypedArrayConstructor,u=o.exportTypedArrayMethod;u("map",function(M){return s(p(this),M,arguments.length>1?arguments[1]:void 0,function(A,I){return new(g(l(A,A.constructor)))(I)})});}),4483:(function(r,v,a){"use strict";var o=a(260),s=a(3671).right,l=o.aTypedArray,p=o.exportTypedArrayMethod;p("reduceRight",function(u){return s(l(this),u,arguments.length,arguments.length>1?arguments[1]:void 0)});}),9368:(function(r,v,a){"use strict";var o=a(260),s=a(3671).left,l=o.aTypedArray,p=o.exportTypedArrayMethod;p("reduce",function(u){return s(l(this),u,arguments.length,arguments.length>1?arguments[1]:void 0)});}),2056:(function(r,v,a){"use strict";var o=a(260),s=o.aTypedArray,l=o.exportTypedArrayMethod,p=Math.floor;l("reverse",function(){for(var u=this,x=s(u).length,M=p(x/2),A=0,I;A<M;)I=u[A],u[A++]=u[--x],u[x]=I;return u});}),3462:(function(r,v,a){"use strict";var o=a(260),s=a(7466),l=a(4590),p=a(7908),g=a(7293),u=o.aTypedArray,x=o.exportTypedArrayMethod,M=g(function(){new Int8Array(1).set({});});x("set",function(I){u(this);var k=l(arguments.length>1?arguments[1]:void 0,1),F=this.length,Y=p(I),D=s(Y.length),j=0;if(D+k>F)throw RangeError("Wrong length");for(;j<D;)this[k+j]=Y[j++];},M);}),678:(function(r,v,a){"use strict";var o=a(260),s=a(6707),l=a(7293),p=o.aTypedArray,g=o.aTypedArrayConstructor,u=o.exportTypedArrayMethod,x=[].slice,M=l(function(){new Int8Array(1).slice();});u("slice",function(I,k){for(var F=x.call(p(this),I,k),Y=s(this,this.constructor),D=0,j=F.length,H=new(g(Y))(j);j>D;)H[D]=F[D++];return H},M);}),7462:(function(r,v,a){"use strict";var o=a(260),s=a(2092).some,l=o.aTypedArray,p=o.exportTypedArrayMethod;p("some",function(u){return s(l(this),u,arguments.length>1?arguments[1]:void 0)});}),3824:(function(r,v,a){"use strict";var o=a(260),s=o.aTypedArray,l=o.exportTypedArrayMethod,p=[].sort;l("sort",function(u){return p.call(s(this),u)});}),5021:(function(r,v,a){"use strict";var o=a(260),s=a(7466),l=a(1400),p=a(6707),g=o.aTypedArray,u=o.exportTypedArrayMethod;u("subarray",function(M,A){var I=g(this),k=I.length,F=l(M,k);return new(p(I,I.constructor))(I.buffer,I.byteOffset+F*I.BYTES_PER_ELEMENT,s((A===void 0?k:l(A,k))-F))});}),2974:(function(r,v,a){"use strict";var o=a(7854),s=a(260),l=a(7293),p=o.Int8Array,g=s.aTypedArray,u=s.exportTypedArrayMethod,x=[].toLocaleString,M=[].slice,A=!!p&&l(function(){x.call(new p(1));}),I=l(function(){return [1,2].toLocaleString()!=new p([1,2]).toLocaleString()})||!l(function(){p.prototype.toLocaleString.call([1,2]);});u("toLocaleString",function(){return x.apply(A?M.call(g(this)):g(this),arguments)},I);}),5016:(function(r,v,a){"use strict";var o=a(260).exportTypedArrayMethod,s=a(7293),l=a(7854),p=l.Uint8Array,g=p&&p.prototype||{},u=[].toString,x=[].join;s(function(){u.call({});})&&(u=function(){return x.call(this)});var M=g.toString!=u;o("toString",u,M);}),2472:(function(r,v,a){var o=a(9843);o("Uint8",function(s){return function(p,g,u){return s(this,p,g,u)}});}),4747:(function(r,v,a){var o=a(7854),s=a(8324),l=a(8533),p=a(8880);for(var g in s){var u=o[g],x=u&&u.prototype;if(x&&x.forEach!==l)try{p(x,"forEach",l);}catch(M){x.forEach=l;}}}),3948:(function(r,v,a){var o=a(7854),s=a(8324),l=a(6992),p=a(8880),g=a(5112),u=g("iterator"),x=g("toStringTag"),M=l.values;for(var A in s){var I=o[A],k=I&&I.prototype;if(k){if(k[u]!==M)try{p(k,u,M);}catch(Y){k[u]=M;}if(k[x]||p(k,x,A),s[A]){for(var F in l)if(k[F]!==l[F])try{p(k,F,l[F]);}catch(Y){k[F]=l[F];}}}}}),1637:(function(r,v,a){"use strict";a(6992);var o=a(2109),s=a(5005),l=a(590),p=a(1320),g=a(2248),u=a(8003),x=a(4994),M=a(9909),A=a(5787),I=a(6656),k=a(9974),F=a(648),Y=a(9670),D=a(111),j=a(30),H=a(9114),J=a(8554),z=a(1246),B=a(5112),R=s("fetch"),G=s("Headers"),V=B("iterator"),$="URLSearchParams",q=$+"Iterator",oe=M.set,ie=M.getterFor($),re=M.getterFor(q),ce=/\+/g,Te=Array(4),De=function(ye){return Te[ye-1]||(Te[ye-1]=RegExp("((?:%[\\da-f]{2}){"+ye+"})","gi"))},we=function(ye){try{return decodeURIComponent(ye)}catch(le){return ye}},Ue=function(ye){var le=ye.replace(ce," "),ue=4;try{return decodeURIComponent(le)}catch(he){for(;ue;)le=le.replace(De(ue--),we);return le}},Le=/[!'()~]|%20/g,Be={"!":"%21","'":"%27","(":"%28",")":"%29","~":"%7E","%20":"+"},be=function(ye){return Be[ye]},Fe=function(ye){return encodeURIComponent(ye).replace(Le,be)},Pe=function(ye,le){if(le)for(var ue=le.split("&"),he=0,de,xe;he<ue.length;)de=ue[he++],de.length&&(xe=de.split("="),ye.push({key:Ue(xe.shift()),value:Ue(xe.join("="))}));},Oe=function(ye){this.entries.length=0,Pe(this.entries,ye);},_e=function(ye,le){if(ye<le)throw TypeError("Not enough arguments")},dt=x(function(le,ue){oe(this,{type:q,iterator:J(ie(le).entries),kind:ue});},"Iterator",function(){var le=re(this),ue=le.kind,he=le.iterator.next(),de=he.value;return he.done||(he.value=ue==="keys"?de.key:ue==="values"?de.value:[de.key,de.value]),he}),$e=function(){A(this,$e,$);var le=arguments.length>0?arguments[0]:void 0,ue=this,he=[],de,xe,ae,Z,ne,fe,He,Ze,ct;if(oe(ue,{type:$,entries:he,updateURL:function(){},updateSearchParams:Oe}),le!==void 0)if(D(le))if(de=z(le),typeof de=="function")for(xe=de.call(le),ae=xe.next;!(Z=ae.call(xe)).done;){if(ne=J(Y(Z.value)),fe=ne.next,(He=fe.call(ne)).done||(Ze=fe.call(ne)).done||!fe.call(ne).done)throw TypeError("Expected sequence with length 2");he.push({key:He.value+"",value:Ze.value+""});}else for(ct in le)I(le,ct)&&he.push({key:ct,value:le[ct]+""});else Pe(he,typeof le=="string"?le.charAt(0)==="?"?le.slice(1):le:le+"");},Je=$e.prototype;g(Je,{append:function(le,ue){_e(arguments.length,2);var he=ie(this);he.entries.push({key:le+"",value:ue+""}),he.updateURL();},delete:function(ye){_e(arguments.length,1);for(var le=ie(this),ue=le.entries,he=ye+"",de=0;de<ue.length;)ue[de].key===he?ue.splice(de,1):de++;le.updateURL();},get:function(le){_e(arguments.length,1);for(var ue=ie(this).entries,he=le+"",de=0;de<ue.length;de++)if(ue[de].key===he)return ue[de].value;return null},getAll:function(le){_e(arguments.length,1);for(var ue=ie(this).entries,he=le+"",de=[],xe=0;xe<ue.length;xe++)ue[xe].key===he&&de.push(ue[xe].value);return de},has:function(le){_e(arguments.length,1);for(var ue=ie(this).entries,he=le+"",de=0;de<ue.length;)if(ue[de++].key===he)return !0;return !1},set:function(le,ue){_e(arguments.length,1);for(var he=ie(this),de=he.entries,xe=!1,ae=le+"",Z=ue+"",ne=0,fe;ne<de.length;ne++)fe=de[ne],fe.key===ae&&(xe?de.splice(ne--,1):(xe=!0,fe.value=Z));xe||de.push({key:ae,value:Z}),he.updateURL();},sort:function(){var le=ie(this),ue=le.entries,he=ue.slice(),de,xe,ae;for(ue.length=0,ae=0;ae<he.length;ae++){for(de=he[ae],xe=0;xe<ae;xe++)if(ue[xe].key>de.key){ue.splice(xe,0,de);break}xe===ae&&ue.push(de);}le.updateURL();},forEach:function(le){for(var ue=ie(this).entries,he=k(le,arguments.length>1?arguments[1]:void 0,3),de=0,xe;de<ue.length;)xe=ue[de++],he(xe.value,xe.key,this);},keys:function(){return new dt(this,"keys")},values:function(){return new dt(this,"values")},entries:function(){return new dt(this,"entries")}},{enumerable:!0}),p(Je,V,Je.entries),p(Je,"toString",function(){for(var le=ie(this).entries,ue=[],he=0,de;he<le.length;)de=le[he++],ue.push(Fe(de.key)+"="+Fe(de.value));return ue.join("&")},{enumerable:!0}),u($e,$),o({global:!0,forced:!l},{URLSearchParams:$e}),!l&&typeof R=="function"&&typeof G=="function"&&o({global:!0,enumerable:!0,forced:!0},{fetch:function(le){var ue=[le],he,de,xe;return arguments.length>1&&(he=arguments[1],D(he)&&(de=he.body,F(de)===$&&(xe=he.headers?new G(he.headers):new G,xe.has("content-type")||xe.set("content-type","application/x-www-form-urlencoded;charset=UTF-8"),he=j(he,{body:H(0,String(de)),headers:H(0,xe)}))),ue.push(he)),R.apply(this,ue)}}),r.exports={URLSearchParams:$e,getState:ie};}),285:(function(r,v,a){"use strict";a(8783);var o=a(2109),s=a(9781),l=a(590),p=a(7854),g=a(6048),u=a(1320),x=a(5787),M=a(6656),A=a(1574),I=a(8457),k=a(8710).codeAt,F=a(3197),Y=a(8003),D=a(1637),j=a(9909),H=p.URL,J=D.URLSearchParams,z=D.getState,B=j.set,R=j.getterFor("URL"),G=Math.floor,V=Math.pow,$="Invalid authority",q="Invalid scheme",oe="Invalid host",ie="Invalid port",re=/[A-Za-z]/,ce=/[\d+-.A-Za-z]/,Te=/\d/,De=/^(0x|0X)/,we=/^[0-7]+$/,Ue=/^\d+$/,Le=/^[\dA-Fa-f]+$/,Be=/[\u0000\t\u000A\u000D #%/:?@[\\]]/,be=/[\u0000\t\u000A\u000D #/:?@[\\]]/,Fe=/^[\u0000-\u001F ]+|[\u0000-\u001F ]+$/g,Pe=/[\t\u000A\u000D]/g,Oe,_e=function(f,P){var _,W,ee;if(P.charAt(0)=="["){if(P.charAt(P.length-1)!="]"||(_=$e(P.slice(1,-1)),!_))return oe;f.host=_;}else if(Z(f)){if(P=F(P),Be.test(P)||(_=dt(P),_===null))return oe;f.host=_;}else {if(be.test(P))return oe;for(_="",W=I(P),ee=0;ee<W.length;ee++)_+=xe(W[ee],le);f.host=_;}},dt=function(f){var P=f.split("."),_,W,ee,Ee,me,Ne,Ve;if(P.length&&P[P.length-1]==""&&P.pop(),_=P.length,_>4)return f;for(W=[],ee=0;ee<_;ee++){if(Ee=P[ee],Ee=="")return f;if(me=10,Ee.length>1&&Ee.charAt(0)=="0"&&(me=De.test(Ee)?16:8,Ee=Ee.slice(me==8?1:2)),Ee==="")Ne=0;else {if(!(me==10?Ue:me==8?we:Le).test(Ee))return f;Ne=parseInt(Ee,me);}W.push(Ne);}for(ee=0;ee<_;ee++)if(Ne=W[ee],ee==_-1){if(Ne>=V(256,5-_))return null}else if(Ne>255)return null;for(Ve=W.pop(),ee=0;ee<W.length;ee++)Ve+=W[ee]*V(256,3-ee);return Ve},$e=function(f){var P=[0,0,0,0,0,0,0,0],_=0,W=null,ee=0,Ee,me,Ne,Ve,Xe,pt,Q,Ge=function(){return f.charAt(ee)};if(Ge()==":"){if(f.charAt(1)!=":")return;ee+=2,_++,W=_;}for(;Ge();){if(_==8)return;if(Ge()==":"){if(W!==null)return;ee++,_++,W=_;continue}for(Ee=me=0;me<4&&Le.test(Ge());)Ee=Ee*16+parseInt(Ge(),16),ee++,me++;if(Ge()=="."){if(me==0||(ee-=me,_>6))return;for(Ne=0;Ge();){if(Ve=null,Ne>0)if(Ge()=="."&&Ne<4)ee++;else return;if(!Te.test(Ge()))return;for(;Te.test(Ge());){if(Xe=parseInt(Ge(),10),Ve===null)Ve=Xe;else {if(Ve==0)return;Ve=Ve*10+Xe;}if(Ve>255)return;ee++;}P[_]=P[_]*256+Ve,Ne++,(Ne==2||Ne==4)&&_++;}if(Ne!=4)return;break}else if(Ge()==":"){if(ee++,!Ge())return}else if(Ge())return;P[_++]=Ee;}if(W!==null)for(pt=_-W,_=7;_!=0&&pt>0;)Q=P[_],P[_--]=P[W+pt-1],P[W+--pt]=Q;else if(_!=8)return;return P},Je=function(f){for(var P=null,_=1,W=null,ee=0,Ee=0;Ee<8;Ee++)f[Ee]!==0?(ee>_&&(P=W,_=ee),W=null,ee=0):(W===null&&(W=Ee),++ee);return ee>_&&(P=W,_=ee),P},ye=function(f){var P,_,W,ee;if(typeof f=="number"){for(P=[],_=0;_<4;_++)P.unshift(f%256),f=G(f/256);return P.join(".")}else if(typeof f=="object"){for(P="",W=Je(f),_=0;_<8;_++)ee&&f[_]===0||(ee&&(ee=!1),W===_?(P+=_?":":"::",ee=!0):(P+=f[_].toString(16),_<7&&(P+=":")));return "["+P+"]"}return f},le={},ue=A({},le,{" ":1,'"':1,"<":1,">":1,"`":1}),he=A({},ue,{"#":1,"?":1,"{":1,"}":1}),de=A({},he,{"/":1,":":1,";":1,"=":1,"@":1,"[":1,"\\":1,"]":1,"^":1,"|":1}),xe=function(f,P){var _=k(f,0);return _>32&&_<127&&!M(P,f)?f:encodeURIComponent(f)},ae={ftp:21,file:null,http:80,https:443,ws:80,wss:443},Z=function(f){return M(ae,f.scheme)},ne=function(f){return f.username!=""||f.password!=""},fe=function(f){return !f.host||f.cannotBeABaseURL||f.scheme=="file"},He=function(f,P){var _;return f.length==2&&re.test(f.charAt(0))&&((_=f.charAt(1))==":"||!P&&_=="|")},Ze=function(f){var P;return f.length>1&&He(f.slice(0,2))&&(f.length==2||(P=f.charAt(2))==="/"||P==="\\"||P==="?"||P==="#")},ct=function(f){var P=f.path,_=P.length;_&&(f.scheme!="file"||_!=1||!He(P[0],!0))&&P.pop();},tt=function(f){return f==="."||f.toLowerCase()==="%2e"},Re=function(f){return f=f.toLowerCase(),f===".."||f==="%2e."||f===".%2e"||f==="%2e%2e"},Ae={},Vt={},bt={},ha={},ga={},Ke={},ze={},We={},ht={},Lt={},xt={},_t={},st={},ve={},ta={},Ra={},aa={},Ct={},Oa={},Wt={},Ot={},It=function(f,P,_,W){var ee=_||Ae,Ee=0,me="",Ne=!1,Ve=!1,Xe=!1,pt,Q,Ge,Kt;for(_||(f.scheme="",f.username="",f.password="",f.host=null,f.port=null,f.path=[],f.query=null,f.fragment=null,f.cannotBeABaseURL=!1,P=P.replace(Fe,"")),P=P.replace(Pe,""),pt=I(P);Ee<=pt.length;){switch(Q=pt[Ee],ee){case Ae:if(Q&&re.test(Q))me+=Q.toLowerCase(),ee=Vt;else {if(_)return q;ee=bt;continue}break;case Vt:if(Q&&(ce.test(Q)||Q=="+"||Q=="-"||Q=="."))me+=Q.toLowerCase();else if(Q==":"){if(_&&(Z(f)!=M(ae,me)||me=="file"&&(ne(f)||f.port!==null)||f.scheme=="file"&&!f.host))return;if(f.scheme=me,_){Z(f)&&ae[f.scheme]==f.port&&(f.port=null);return}me="",f.scheme=="file"?ee=ve:Z(f)&&W&&W.scheme==f.scheme?ee=ha:Z(f)?ee=We:pt[Ee+1]=="/"?(ee=ga,Ee++):(f.cannotBeABaseURL=!0,f.path.push(""),ee=Oa);}else {if(_)return q;me="",ee=bt,Ee=0;continue}break;case bt:if(!W||W.cannotBeABaseURL&&Q!="#")return q;if(W.cannotBeABaseURL&&Q=="#"){f.scheme=W.scheme,f.path=W.path.slice(),f.query=W.query,f.fragment="",f.cannotBeABaseURL=!0,ee=Ot;break}ee=W.scheme=="file"?ve:Ke;continue;case ha:if(Q=="/"&&pt[Ee+1]=="/")ee=ht,Ee++;else {ee=Ke;continue}break;case ga:if(Q=="/"){ee=Lt;break}else {ee=Ct;continue}case Ke:if(f.scheme=W.scheme,Q==Oe)f.username=W.username,f.password=W.password,f.host=W.host,f.port=W.port,f.path=W.path.slice(),f.query=W.query;else if(Q=="/"||Q=="\\"&&Z(f))ee=ze;else if(Q=="?")f.username=W.username,f.password=W.password,f.host=W.host,f.port=W.port,f.path=W.path.slice(),f.query="",ee=Wt;else if(Q=="#")f.username=W.username,f.password=W.password,f.host=W.host,f.port=W.port,f.path=W.path.slice(),f.query=W.query,f.fragment="",ee=Ot;else {f.username=W.username,f.password=W.password,f.host=W.host,f.port=W.port,f.path=W.path.slice(),f.path.pop(),ee=Ct;continue}break;case ze:if(Z(f)&&(Q=="/"||Q=="\\"))ee=ht;else if(Q=="/")ee=Lt;else {f.username=W.username,f.password=W.password,f.host=W.host,f.port=W.port,ee=Ct;continue}break;case We:if(ee=ht,Q!="/"||me.charAt(Ee+1)!="/")continue;Ee++;break;case ht:if(Q!="/"&&Q!="\\"){ee=Lt;continue}break;case Lt:if(Q=="@"){Ne&&(me="%40"+me),Ne=!0,Ge=I(me);for(var ui=0;ui<Ge.length;ui++){var Pi=Ge[ui];if(Pi==":"&&!Xe){Xe=!0;continue}var Ri=xe(Pi,de);Xe?f.password+=Ri:f.username+=Ri;}me="";}else if(Q==Oe||Q=="/"||Q=="?"||Q=="#"||Q=="\\"&&Z(f)){if(Ne&&me=="")return $;Ee-=I(me).length+1,me="",ee=xt;}else me+=Q;break;case xt:case _t:if(_&&f.scheme=="file"){ee=Ra;continue}else if(Q==":"&&!Ve){if(me=="")return oe;if(Kt=_e(f,me),Kt)return Kt;if(me="",ee=st,_==_t)return}else if(Q==Oe||Q=="/"||Q=="?"||Q=="#"||Q=="\\"&&Z(f)){if(Z(f)&&me=="")return oe;if(_&&me==""&&(ne(f)||f.port!==null))return;if(Kt=_e(f,me),Kt)return Kt;if(me="",ee=aa,_)return;continue}else Q=="["?Ve=!0:Q=="]"&&(Ve=!1),me+=Q;break;case st:if(Te.test(Q))me+=Q;else if(Q==Oe||Q=="/"||Q=="?"||Q=="#"||Q=="\\"&&Z(f)||_){if(me!=""){var fi=parseInt(me,10);if(fi>65535)return ie;f.port=Z(f)&&fi===ae[f.scheme]?null:fi,me="";}if(_)return;ee=aa;continue}else return ie;break;case ve:if(f.scheme="file",Q=="/"||Q=="\\")ee=ta;else if(W&&W.scheme=="file")if(Q==Oe)f.host=W.host,f.path=W.path.slice(),f.query=W.query;else if(Q=="?")f.host=W.host,f.path=W.path.slice(),f.query="",ee=Wt;else if(Q=="#")f.host=W.host,f.path=W.path.slice(),f.query=W.query,f.fragment="",ee=Ot;else {Ze(pt.slice(Ee).join(""))||(f.host=W.host,f.path=W.path.slice(),ct(f)),ee=Ct;continue}else {ee=Ct;continue}break;case ta:if(Q=="/"||Q=="\\"){ee=Ra;break}W&&W.scheme=="file"&&!Ze(pt.slice(Ee).join(""))&&(He(W.path[0],!0)?f.path.push(W.path[0]):f.host=W.host),ee=Ct;continue;case Ra:if(Q==Oe||Q=="/"||Q=="\\"||Q=="?"||Q=="#"){if(!_&&He(me))ee=Ct;else if(me==""){if(f.host="",_)return;ee=aa;}else {if(Kt=_e(f,me),Kt)return Kt;if(f.host=="localhost"&&(f.host=""),_)return;me="",ee=aa;}continue}else me+=Q;break;case aa:if(Z(f)){if(ee=Ct,Q!="/"&&Q!="\\")continue}else if(!_&&Q=="?")f.query="",ee=Wt;else if(!_&&Q=="#")f.fragment="",ee=Ot;else if(Q!=Oe&&(ee=Ct,Q!="/"))continue;break;case Ct:if(Q==Oe||Q=="/"||Q=="\\"&&Z(f)||!_&&(Q=="?"||Q=="#")){if(Re(me)?(ct(f),Q!="/"&&!(Q=="\\"&&Z(f))&&f.path.push("")):tt(me)?Q!="/"&&!(Q=="\\"&&Z(f))&&f.path.push(""):(f.scheme=="file"&&!f.path.length&&He(me)&&(f.host&&(f.host=""),me=me.charAt(0)+":"),f.path.push(me)),me="",f.scheme=="file"&&(Q==Oe||Q=="?"||Q=="#"))for(;f.path.length>1&&f.path[0]==="";)f.path.shift();Q=="?"?(f.query="",ee=Wt):Q=="#"&&(f.fragment="",ee=Ot);}else me+=xe(Q,he);break;case Oa:Q=="?"?(f.query="",ee=Wt):Q=="#"?(f.fragment="",ee=Ot):Q!=Oe&&(f.path[0]+=xe(Q,le));break;case Wt:!_&&Q=="#"?(f.fragment="",ee=Ot):Q!=Oe&&(Q=="'"&&Z(f)?f.query+="%27":Q=="#"?f.query+="%23":f.query+=xe(Q,le));break;case Ot:Q!=Oe&&(f.fragment+=xe(Q,ue));break}Ee++;}},Zt=function(P){var _=x(this,Zt,"URL"),W=arguments.length>1?arguments[1]:void 0,ee=String(P),Ee=B(_,{type:"URL"}),me,Ne;if(W!==void 0){if(W instanceof Zt)me=R(W);else if(Ne=It(me={},String(W)),Ne)throw TypeError(Ne)}if(Ne=It(Ee,ee,null,me),Ne)throw TypeError(Ne);var Ve=Ee.searchParams=new J,Xe=z(Ve);Xe.updateSearchParams(Ee.query),Xe.updateURL=function(){Ee.query=String(Ve)||null;},s||(_.href=C.call(_),_.origin=b.call(_),_.protocol=S.call(_),_.username=n.call(_),_.password=m.call(_),_.host=y.call(_),_.hostname=w.call(_),_.port=N.call(_),_.pathname=L.call(_),_.search=X.call(_),_.searchParams=te.call(_),_.hash=K.call(_));},T=Zt.prototype,C=function(){var f=R(this),P=f.scheme,_=f.username,W=f.password,ee=f.host,Ee=f.port,me=f.path,Ne=f.query,Ve=f.fragment,Xe=P+":";return ee!==null?(Xe+="//",ne(f)&&(Xe+=_+(W?":"+W:"")+"@"),Xe+=ye(ee),Ee!==null&&(Xe+=":"+Ee)):P=="file"&&(Xe+="//"),Xe+=f.cannotBeABaseURL?me[0]:me.length?"/"+me.join("/"):"",Ne!==null&&(Xe+="?"+Ne),Ve!==null&&(Xe+="#"+Ve),Xe},b=function(){var f=R(this),P=f.scheme,_=f.port;if(P=="blob")try{return new URL(P.path[0]).origin}catch(W){return "null"}return P=="file"||!Z(f)?"null":P+"://"+ye(f.host)+(_!==null?":"+_:"")},S=function(){return R(this).scheme+":"},n=function(){return R(this).username},m=function(){return R(this).password},y=function(){var f=R(this),P=f.host,_=f.port;return P===null?"":_===null?ye(P):ye(P)+":"+_},w=function(){var f=R(this).host;return f===null?"":ye(f)},N=function(){var f=R(this).port;return f===null?"":String(f)},L=function(){var f=R(this),P=f.path;return f.cannotBeABaseURL?P[0]:P.length?"/"+P.join("/"):""},X=function(){var f=R(this).query;return f?"?"+f:""},te=function(){return R(this).searchParams},K=function(){var f=R(this).fragment;return f?"#"+f:""},se=function(f,P){return {get:f,set:P,configurable:!0,enumerable:!0}};if(s&&g(T,{href:se(C,function(f){var P=R(this),_=String(f),W=It(P,_);if(W)throw TypeError(W);z(P.searchParams).updateSearchParams(P.query);}),origin:se(b),protocol:se(S,function(f){var P=R(this);It(P,String(f)+":",Ae);}),username:se(n,function(f){var P=R(this),_=I(String(f));if(!fe(P)){P.username="";for(var W=0;W<_.length;W++)P.username+=xe(_[W],de);}}),password:se(m,function(f){var P=R(this),_=I(String(f));if(!fe(P)){P.password="";for(var W=0;W<_.length;W++)P.password+=xe(_[W],de);}}),host:se(y,function(f){var P=R(this);P.cannotBeABaseURL||It(P,String(f),xt);}),hostname:se(w,function(f){var P=R(this);P.cannotBeABaseURL||It(P,String(f),_t);}),port:se(N,function(f){var P=R(this);fe(P)||(f=String(f),f==""?P.port=null:It(P,f,st));}),pathname:se(L,function(f){var P=R(this);P.cannotBeABaseURL||(P.path=[],It(P,f+"",aa));}),search:se(X,function(f){var P=R(this);f=String(f),f==""?P.query=null:(f.charAt(0)=="?"&&(f=f.slice(1)),P.query="",It(P,f,Wt)),z(P.searchParams).updateSearchParams(P.query);}),searchParams:se(te),hash:se(K,function(f){var P=R(this);if(f=String(f),f==""){P.fragment=null;return}f.charAt(0)=="#"&&(f=f.slice(1)),P.fragment="",It(P,f,Ot);})}),u(T,"toJSON",function(){return C.call(this)},{enumerable:!0}),u(T,"toString",function(){return C.call(this)},{enumerable:!0}),H){var Ye=H.createObjectURL,Me=H.revokeObjectURL;Ye&&u(Zt,"createObjectURL",function(P){return Ye.apply(H,arguments)}),Me&&u(Zt,"revokeObjectURL",function(P){return Me.apply(H,arguments)});}Y(Zt,"URL"),o({global:!0,forced:!l,sham:!s},{URL:Zt});})},ge={};function E(r){if(ge[r])return ge[r].exports;var v=ge[r]={exports:{}};return O[r](v,v.exports,E),v.exports}((function(){E.d=function(r,v){for(var a in v)E.o(v,a)&&!E.o(r,a)&&Object.defineProperty(r,a,{enumerable:!0,get:v[a]});};}))(),(function(){E.g=(function(){if(typeof globalThis=="object")return globalThis;try{return this||new Function("return this")()}catch(r){if(typeof window=="object")return window}})();})(),(function(){E.o=function(r,v){return Object.prototype.hasOwnProperty.call(r,v)};})(),(function(){E.r=function(r){typeof Symbol<"u"&&Symbol.toStringTag&&Object.defineProperty(r,Symbol.toStringTag,{value:"Module"}),Object.defineProperty(r,"__esModule",{value:!0});};})();var U={};return (function(){"use strict";E.r(U),E.d(U,{Dropzone:function(){return ve},default:function(){return Zt}});var r=E(2222),v=E(7327),a=E(2772),o=E(6992),s=E(1249),l=E(7042),p=E(561),g=E(8264),u=E(8309),x=E(489),M=E(1539),A=E(4916),I=E(9714),k=E(8783),F=E(4723),Y=E(5306),D=E(3123),j=E(3210),H=E(2472),J=E(2990),z=E(8927),B=E(3105),R=E(5035),G=E(4345),V=E(7174),$=E(2846),q=E(4731),oe=E(7209),ie=E(6319),re=E(8867),ce=E(7789),Te=E(3739),De=E(9368),we=E(4483),Ue=E(2056),Le=E(3462),Be=E(678),be=E(7462),Fe=E(3824),Pe=E(5021),Oe=E(2974),_e=E(5016),dt=E(4747),$e=E(3948),Je=E(285);function ye(T,C){var b;if(typeof Symbol>"u"||T[Symbol.iterator]==null){if(Array.isArray(T)||(b=le(T))||C&&T&&typeof T.length=="number"){b&&(T=b);var S=0,n=function(){};return {s:n,n:function(){return S>=T.length?{done:!0}:{done:!1,value:T[S++]}},e:function(L){throw L},f:n}}throw new TypeError(`Invalid attempt to iterate non-iterable instance.
In order to be iterable, non-array objects must have a [Symbol.iterator]() method.`)}var m=!0,y=!1,w;return {s:function(){b=T[Symbol.iterator]();},n:function(){var L=b.next();return m=L.done,L},e:function(L){y=!0,w=L;},f:function(){try{!m&&b.return!=null&&b.return();}finally{if(y)throw w}}}}function le(T,C){if(T){if(typeof T=="string")return ue(T,C);var b=Object.prototype.toString.call(T).slice(8,-1);if(b==="Object"&&T.constructor&&(b=T.constructor.name),b==="Map"||b==="Set")return Array.from(T);if(b==="Arguments"||/^(?:Ui|I)nt(?:8|16|32)(?:Clamped)?Array$/.test(b))return ue(T,C)}}function ue(T,C){(C==null||C>T.length)&&(C=T.length);for(var b=0,S=new Array(C);b<C;b++)S[b]=T[b];return S}function he(T,C){if(!(T instanceof C))throw new TypeError("Cannot call a class as a function")}function de(T,C){for(var b=0;b<C.length;b++){var S=C[b];S.enumerable=S.enumerable||!1,S.configurable=!0,"value"in S&&(S.writable=!0),Object.defineProperty(T,S.key,S);}}function xe(T,C,b){return C&&de(T.prototype,C),b&&de(T,b),T}var ae=(function(){function T(){he(this,T);}return xe(T,[{key:"on",value:function(b,S){return this._callbacks=this._callbacks||{},this._callbacks[b]||(this._callbacks[b]=[]),this._callbacks[b].push(S),this}},{key:"emit",value:function(b){this._callbacks=this._callbacks||{};for(var S=this._callbacks[b],n=arguments.length,m=new Array(n>1?n-1:0),y=1;y<n;y++)m[y-1]=arguments[y];if(S){var w=ye(S,!0),N;try{for(w.s();!(N=w.n()).done;){var L=N.value;L.apply(this,m);}}catch(X){w.e(X);}finally{w.f();}}return this.element&&this.element.dispatchEvent(this.makeEvent("dropzone:"+b,{args:m})),this}},{key:"makeEvent",value:function(b,S){var n={bubbles:!0,cancelable:!0,detail:S};if(typeof window.CustomEvent=="function")return new CustomEvent(b,n);var m=document.createEvent("CustomEvent");return m.initCustomEvent(b,n.bubbles,n.cancelable,n.detail),m}},{key:"off",value:function(b,S){if(!this._callbacks||arguments.length===0)return this._callbacks={},this;var n=this._callbacks[b];if(!n)return this;if(arguments.length===1)return delete this._callbacks[b],this;for(var m=0;m<n.length;m++){var y=n[m];if(y===S){n.splice(m,1);break}}return this}}]),T})(),Z='<div class="dz-preview dz-file-preview"> <div class="dz-image"><img data-dz-thumbnail/></div> <div class="dz-details"> <div class="dz-size"><span data-dz-size></span></div> <div class="dz-filename"><span data-dz-name></span></div> </div> <div class="dz-progress"> <span class="dz-upload" data-dz-uploadprogress></span> </div> <div class="dz-error-message"><span data-dz-errormessage></span></div> <div class="dz-success-mark"> <svg width="54px" height="54px" viewBox="0 0 54 54" version="1.1" xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink"> <title>Check</title> <g stroke="none" stroke-width="1" fill="none" fill-rule="evenodd"> <path d="M23.5,31.8431458 L17.5852419,25.9283877 C16.0248253,24.3679711 13.4910294,24.366835 11.9289322,25.9289322 C10.3700136,27.4878508 10.3665912,30.0234455 11.9283877,31.5852419 L20.4147581,40.0716123 C20.5133999,40.1702541 20.6159315,40.2626649 20.7218615,40.3488435 C22.2835669,41.8725651 24.794234,41.8626202 26.3461564,40.3106978 L43.3106978,23.3461564 C44.8771021,21.7797521 44.8758057,19.2483887 43.3137085,17.6862915 C41.7547899,16.1273729 39.2176035,16.1255422 37.6538436,17.6893022 L23.5,31.8431458 Z M27,53 C41.3594035,53 53,41.3594035 53,27 C53,12.6405965 41.3594035,1 27,1 C12.6405965,1 1,12.6405965 1,27 C1,41.3594035 12.6405965,53 27,53 Z" stroke-opacity="0.198794158" stroke="#747474" fill-opacity="0.816519475" fill="#FFFFFF"></path> </g> </svg> </div> <div class="dz-error-mark"> <svg width="54px" height="54px" viewBox="0 0 54 54" version="1.1" xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink"> <title>Error</title> <g stroke="none" stroke-width="1" fill="none" fill-rule="evenodd"> <g stroke="#747474" stroke-opacity="0.198794158" fill="#FFFFFF" fill-opacity="0.816519475"> <path d="M32.6568542,29 L38.3106978,23.3461564 C39.8771021,21.7797521 39.8758057,19.2483887 38.3137085,17.6862915 C36.7547899,16.1273729 34.2176035,16.1255422 32.6538436,17.6893022 L27,23.3431458 L21.3461564,17.6893022 C19.7823965,16.1255422 17.2452101,16.1273729 15.6862915,17.6862915 C14.1241943,19.2483887 14.1228979,21.7797521 15.6893022,23.3461564 L21.3431458,29 L15.6893022,34.6538436 C14.1228979,36.2202479 14.1241943,38.7516113 15.6862915,40.3137085 C17.2452101,41.8726271 19.7823965,41.8744578 21.3461564,40.3106978 L27,34.6568542 L32.6538436,40.3106978 C34.2176035,41.8744578 36.7547899,41.8726271 38.3137085,40.3137085 C39.8758057,38.7516113 39.8771021,36.2202479 38.3106978,34.6538436 L32.6568542,29 Z M27,53 C41.3594035,53 53,41.3594035 53,27 C53,12.6405965 41.3594035,1 27,1 C12.6405965,1 1,12.6405965 1,27 C1,41.3594035 12.6405965,53 27,53 Z"></path> </g> </g> </svg> </div> </div> ',ne=Z;function fe(T,C){var b;if(typeof Symbol>"u"||T[Symbol.iterator]==null){if(Array.isArray(T)||(b=He(T))||C&&T&&typeof T.length=="number"){b&&(T=b);var S=0,n=function(){};return {s:n,n:function(){return S>=T.length?{done:!0}:{done:!1,value:T[S++]}},e:function(L){throw L},f:n}}throw new TypeError(`Invalid attempt to iterate non-iterable instance.
In order to be iterable, non-array objects must have a [Symbol.iterator]() method.`)}var m=!0,y=!1,w;return {s:function(){b=T[Symbol.iterator]();},n:function(){var L=b.next();return m=L.done,L},e:function(L){y=!0,w=L;},f:function(){try{!m&&b.return!=null&&b.return();}finally{if(y)throw w}}}}function He(T,C){if(T){if(typeof T=="string")return Ze(T,C);var b=Object.prototype.toString.call(T).slice(8,-1);if(b==="Object"&&T.constructor&&(b=T.constructor.name),b==="Map"||b==="Set")return Array.from(T);if(b==="Arguments"||/^(?:Ui|I)nt(?:8|16|32)(?:Clamped)?Array$/.test(b))return Ze(T,C)}}function Ze(T,C){(C==null||C>T.length)&&(C=T.length);for(var b=0,S=new Array(C);b<C;b++)S[b]=T[b];return S}var ct={url:null,method:"post",withCredentials:!1,timeout:null,parallelUploads:2,uploadMultiple:!1,chunking:!1,forceChunking:!1,chunkSize:2e6,parallelChunkUploads:!1,retryChunks:!1,retryChunksLimit:3,maxFilesize:256,paramName:"file",createImageThumbnails:!0,maxThumbnailFilesize:10,thumbnailWidth:120,thumbnailHeight:120,thumbnailMethod:"crop",resizeWidth:null,resizeHeight:null,resizeMimeType:null,resizeQuality:.8,resizeMethod:"contain",filesizeBase:1e3,maxFiles:null,headers:null,clickable:!0,ignoreHiddenFiles:!0,acceptedFiles:null,acceptedMimeTypes:null,autoProcessQueue:!0,autoQueue:!0,addRemoveLinks:!1,previewsContainer:null,disablePreviews:!1,hiddenInputContainer:"body",capture:null,renameFilename:null,renameFile:null,forceFallback:!1,dictDefaultMessage:"Drop files here to upload",dictFallbackMessage:"Your browser does not support drag'n'drop file uploads.",dictFallbackText:"Please use the fallback form below to upload your files like in the olden days.",dictFileTooBig:"File is too big ({{filesize}}MiB). Max filesize: {{maxFilesize}}MiB.",dictInvalidFileType:"You can't upload files of this type.",dictResponseError:"Server responded with {{statusCode}} code.",dictCancelUpload:"Cancel upload",dictUploadCanceled:"Upload canceled.",dictCancelUploadConfirmation:"Are you sure you want to cancel this upload?",dictRemoveFile:"Remove file",dictRemoveFileConfirmation:null,dictMaxFilesExceeded:"You can not upload any more files.",dictFileSizeUnits:{tb:"TB",gb:"GB",mb:"MB",kb:"KB",b:"b"},init:function(){},params:function(C,b,S){if(S)return {dzuuid:S.file.upload.uuid,dzchunkindex:S.index,dztotalfilesize:S.file.size,dzchunksize:this.options.chunkSize,dztotalchunkcount:S.file.upload.totalChunkCount,dzchunkbyteoffset:S.index*this.options.chunkSize}},accept:function(C,b){return b()},chunksUploaded:function(C,b){b();},fallback:function(){var C;this.element.className="".concat(this.element.className," dz-browser-not-supported");var b=fe(this.element.getElementsByTagName("div"),!0),S;try{for(b.s();!(S=b.n()).done;){var n=S.value;if(/(^| )dz-message($| )/.test(n.className)){C=n,n.className="dz-message";break}}}catch(y){b.e(y);}finally{b.f();}C||(C=ve.createElement('<div class="dz-message"><span></span></div>'),this.element.appendChild(C));var m=C.getElementsByTagName("span")[0];return m&&(m.textContent!=null?m.textContent=this.options.dictFallbackMessage:m.innerText!=null&&(m.innerText=this.options.dictFallbackMessage)),this.element.appendChild(this.getFallbackForm())},resize:function(C,b,S,n){var m={srcX:0,srcY:0,srcWidth:C.width,srcHeight:C.height},y=C.width/C.height;b==null&&S==null?(b=m.srcWidth,S=m.srcHeight):b==null?b=S*y:S==null&&(S=b/y),b=Math.min(b,m.srcWidth),S=Math.min(S,m.srcHeight);var w=b/S;if(m.srcWidth>b||m.srcHeight>S)if(n==="crop")y>w?(m.srcHeight=C.height,m.srcWidth=m.srcHeight*w):(m.srcWidth=C.width,m.srcHeight=m.srcWidth/w);else if(n==="contain")y>w?S=b/y:b=S*y;else throw new Error("Unknown resizeMethod '".concat(n,"'"));return m.srcX=(C.width-m.srcWidth)/2,m.srcY=(C.height-m.srcHeight)/2,m.trgWidth=b,m.trgHeight=S,m},transformFile:function(C,b){return (this.options.resizeWidth||this.options.resizeHeight)&&C.type.match(/image.*/)?this.resizeImage(C,this.options.resizeWidth,this.options.resizeHeight,this.options.resizeMethod,b):b(C)},previewTemplate:ne,drop:function(C){return this.element.classList.remove("dz-drag-hover")},dragstart:function(C){},dragend:function(C){return this.element.classList.remove("dz-drag-hover")},dragenter:function(C){return this.element.classList.add("dz-drag-hover")},dragover:function(C){return this.element.classList.add("dz-drag-hover")},dragleave:function(C){return this.element.classList.remove("dz-drag-hover")},paste:function(C){},reset:function(){return this.element.classList.remove("dz-started")},addedfile:function(C){var b=this;if(this.element===this.previewsContainer&&this.element.classList.add("dz-started"),this.previewsContainer&&!this.options.disablePreviews){C.previewElement=ve.createElement(this.options.previewTemplate.trim()),C.previewTemplate=C.previewElement,this.previewsContainer.appendChild(C.previewElement);var S=fe(C.previewElement.querySelectorAll("[data-dz-name]"),!0),n;try{for(S.s();!(n=S.n()).done;){var m=n.value;m.textContent=C.name;}}catch(K){S.e(K);}finally{S.f();}var y=fe(C.previewElement.querySelectorAll("[data-dz-size]"),!0),w;try{for(y.s();!(w=y.n()).done;)m=w.value,m.innerHTML=this.filesize(C.size);}catch(K){y.e(K);}finally{y.f();}this.options.addRemoveLinks&&(C._removeLink=ve.createElement('<a class="dz-remove" href="javascript:undefined;" data-dz-remove>'.concat(this.options.dictRemoveFile,"</a>")),C.previewElement.appendChild(C._removeLink));var N=function(se){return se.preventDefault(),se.stopPropagation(),C.status===ve.UPLOADING?ve.confirm(b.options.dictCancelUploadConfirmation,function(){return b.removeFile(C)}):b.options.dictRemoveFileConfirmation?ve.confirm(b.options.dictRemoveFileConfirmation,function(){return b.removeFile(C)}):b.removeFile(C)},L=fe(C.previewElement.querySelectorAll("[data-dz-remove]"),!0),X;try{for(L.s();!(X=L.n()).done;){var te=X.value;te.addEventListener("click",N);}}catch(K){L.e(K);}finally{L.f();}}},removedfile:function(C){return C.previewElement!=null&&C.previewElement.parentNode!=null&&C.previewElement.parentNode.removeChild(C.previewElement),this._updateMaxFilesReachedClass()},thumbnail:function(C,b){if(C.previewElement){C.previewElement.classList.remove("dz-file-preview");var S=fe(C.previewElement.querySelectorAll("[data-dz-thumbnail]"),!0),n;try{for(S.s();!(n=S.n()).done;){var m=n.value;m.alt=C.name,m.src=b;}}catch(y){S.e(y);}finally{S.f();}return setTimeout(function(){return C.previewElement.classList.add("dz-image-preview")},1)}},error:function(C,b){if(C.previewElement){C.previewElement.classList.add("dz-error"),typeof b!="string"&&b.error&&(b=b.error);var S=fe(C.previewElement.querySelectorAll("[data-dz-errormessage]"),!0),n;try{for(S.s();!(n=S.n()).done;){var m=n.value;m.textContent=b;}}catch(y){S.e(y);}finally{S.f();}}},errormultiple:function(){},processing:function(C){if(C.previewElement&&(C.previewElement.classList.add("dz-processing"),C._removeLink))return C._removeLink.innerHTML=this.options.dictCancelUpload},processingmultiple:function(){},uploadprogress:function(C,b,S){if(C.previewElement){var n=fe(C.previewElement.querySelectorAll("[data-dz-uploadprogress]"),!0),m;try{for(n.s();!(m=n.n()).done;){var y=m.value;y.nodeName==="PROGRESS"?y.value=b:y.style.width="".concat(b,"%");}}catch(w){n.e(w);}finally{n.f();}}},totaluploadprogress:function(){},sending:function(){},sendingmultiple:function(){},success:function(C){if(C.previewElement)return C.previewElement.classList.add("dz-success")},successmultiple:function(){},canceled:function(C){return this.emit("error",C,this.options.dictUploadCanceled)},canceledmultiple:function(){},complete:function(C){if(C._removeLink&&(C._removeLink.innerHTML=this.options.dictRemoveFile),C.previewElement)return C.previewElement.classList.add("dz-complete")},completemultiple:function(){},maxfilesexceeded:function(){},maxfilesreached:function(){},queuecomplete:function(){},addedfiles:function(){}},tt=ct;function Re(T){"@babel/helpers - typeof";return typeof Symbol=="function"&&typeof Symbol.iterator=="symbol"?Re=function(b){return typeof b}:Re=function(b){return b&&typeof Symbol=="function"&&b.constructor===Symbol&&b!==Symbol.prototype?"symbol":typeof b},Re(T)}function Ae(T,C){var b;if(typeof Symbol>"u"||T[Symbol.iterator]==null){if(Array.isArray(T)||(b=Vt(T))||C&&T&&typeof T.length=="number"){b&&(T=b);var S=0,n=function(){};return {s:n,n:function(){return S>=T.length?{done:!0}:{done:!1,value:T[S++]}},e:function(L){throw L},f:n}}throw new TypeError(`Invalid attempt to iterate non-iterable instance.
In order to be iterable, non-array objects must have a [Symbol.iterator]() method.`)}var m=!0,y=!1,w;return {s:function(){b=T[Symbol.iterator]();},n:function(){var L=b.next();return m=L.done,L},e:function(L){y=!0,w=L;},f:function(){try{!m&&b.return!=null&&b.return();}finally{if(y)throw w}}}}function Vt(T,C){if(T){if(typeof T=="string")return bt(T,C);var b=Object.prototype.toString.call(T).slice(8,-1);if(b==="Object"&&T.constructor&&(b=T.constructor.name),b==="Map"||b==="Set")return Array.from(T);if(b==="Arguments"||/^(?:Ui|I)nt(?:8|16|32)(?:Clamped)?Array$/.test(b))return bt(T,C)}}function bt(T,C){(C==null||C>T.length)&&(C=T.length);for(var b=0,S=new Array(C);b<C;b++)S[b]=T[b];return S}function ha(T,C){if(!(T instanceof C))throw new TypeError("Cannot call a class as a function")}function ga(T,C){for(var b=0;b<C.length;b++){var S=C[b];S.enumerable=S.enumerable||!1,S.configurable=!0,"value"in S&&(S.writable=!0),Object.defineProperty(T,S.key,S);}}function Ke(T,C,b){return C&&ga(T.prototype,C),b&&ga(T,b),T}function ze(T,C){if(typeof C!="function"&&C!==null)throw new TypeError("Super expression must either be null or a function");T.prototype=Object.create(C&&C.prototype,{constructor:{value:T,writable:!0,configurable:!0}}),C&&We(T,C);}function We(T,C){return We=Object.setPrototypeOf||function(S,n){return S.__proto__=n,S},We(T,C)}function ht(T){var C=_t();return function(){var S=st(T),n;if(C){var m=st(this).constructor;n=Reflect.construct(S,arguments,m);}else n=S.apply(this,arguments);return Lt(this,n)}}function Lt(T,C){return C&&(Re(C)==="object"||typeof C=="function")?C:xt(T)}function xt(T){if(T===void 0)throw new ReferenceError("this hasn't been initialised - super() hasn't been called");return T}function _t(){if(typeof Reflect>"u"||!Reflect.construct||Reflect.construct.sham)return !1;if(typeof Proxy=="function")return !0;try{return Date.prototype.toString.call(Reflect.construct(Date,[],function(){})),!0}catch(T){return !1}}function st(T){return st=Object.setPrototypeOf?Object.getPrototypeOf:function(b){return b.__proto__||Object.getPrototypeOf(b)},st(T)}var ve=(function(T){ze(b,T);var C=ht(b);function b(S,n){var m;ha(this,b),m=C.call(this);var y,w;if(m.element=S,m.version=b.version,m.clickableElements=[],m.listeners=[],m.files=[],typeof m.element=="string"&&(m.element=document.querySelector(m.element)),!m.element||m.element.nodeType==null)throw new Error("Invalid dropzone element.");if(m.element.dropzone)throw new Error("Dropzone already attached.");b.instances.push(xt(m)),m.element.dropzone=xt(m);var N=(w=b.optionsForElement(m.element))!=null?w:{};if(m.options=b.extend({},tt,N,n??{}),m.options.previewTemplate=m.options.previewTemplate.replace(/\n*/g,""),m.options.forceFallback||!b.isBrowserSupported())return Lt(m,m.options.fallback.call(xt(m)));if(m.options.url==null&&(m.options.url=m.element.getAttribute("action")),!m.options.url)throw new Error("No URL provided.");if(m.options.acceptedFiles&&m.options.acceptedMimeTypes)throw new Error("You can't provide both 'acceptedFiles' and 'acceptedMimeTypes'. 'acceptedMimeTypes' is deprecated.");if(m.options.uploadMultiple&&m.options.chunking)throw new Error("You cannot set both: uploadMultiple and chunking.");return m.options.acceptedMimeTypes&&(m.options.acceptedFiles=m.options.acceptedMimeTypes,delete m.options.acceptedMimeTypes),m.options.renameFilename!=null&&(m.options.renameFile=function(L){return m.options.renameFilename.call(xt(m),L.name,L)}),typeof m.options.method=="string"&&(m.options.method=m.options.method.toUpperCase()),(y=m.getExistingFallback())&&y.parentNode&&y.parentNode.removeChild(y),m.options.previewsContainer!==!1&&(m.options.previewsContainer?m.previewsContainer=b.getElement(m.options.previewsContainer,"previewsContainer"):m.previewsContainer=m.element),m.options.clickable&&(m.options.clickable===!0?m.clickableElements=[m.element]:m.clickableElements=b.getElements(m.options.clickable,"clickable")),m.init(),m}return Ke(b,[{key:"getAcceptedFiles",value:function(){return this.files.filter(function(n){return n.accepted}).map(function(n){return n})}},{key:"getRejectedFiles",value:function(){return this.files.filter(function(n){return !n.accepted}).map(function(n){return n})}},{key:"getFilesWithStatus",value:function(n){return this.files.filter(function(m){return m.status===n}).map(function(m){return m})}},{key:"getQueuedFiles",value:function(){return this.getFilesWithStatus(b.QUEUED)}},{key:"getUploadingFiles",value:function(){return this.getFilesWithStatus(b.UPLOADING)}},{key:"getAddedFiles",value:function(){return this.getFilesWithStatus(b.ADDED)}},{key:"getActiveFiles",value:function(){return this.files.filter(function(n){return n.status===b.UPLOADING||n.status===b.QUEUED}).map(function(n){return n})}},{key:"init",value:function(){var n=this;if(this.element.tagName==="form"&&this.element.setAttribute("enctype","multipart/form-data"),this.element.classList.contains("dropzone")&&!this.element.querySelector(".dz-message")&&this.element.appendChild(b.createElement('<div class="dz-default dz-message"><button class="dz-button" type="button">'.concat(this.options.dictDefaultMessage,"</button></div>"))),this.clickableElements.length){var m=function te(){n.hiddenFileInput&&n.hiddenFileInput.parentNode.removeChild(n.hiddenFileInput),n.hiddenFileInput=document.createElement("input"),n.hiddenFileInput.setAttribute("type","file"),(n.options.maxFiles===null||n.options.maxFiles>1)&&n.hiddenFileInput.setAttribute("multiple","multiple"),n.hiddenFileInput.className="dz-hidden-input",n.options.acceptedFiles!==null&&n.hiddenFileInput.setAttribute("accept",n.options.acceptedFiles),n.options.capture!==null&&n.hiddenFileInput.setAttribute("capture",n.options.capture),n.hiddenFileInput.setAttribute("tabindex","-1"),n.hiddenFileInput.style.visibility="hidden",n.hiddenFileInput.style.position="absolute",n.hiddenFileInput.style.top="0",n.hiddenFileInput.style.left="0",n.hiddenFileInput.style.height="0",n.hiddenFileInput.style.width="0",b.getElement(n.options.hiddenInputContainer,"hiddenInputContainer").appendChild(n.hiddenFileInput),n.hiddenFileInput.addEventListener("change",function(){var K=n.hiddenFileInput.files;if(K.length){var se=Ae(K,!0),Ye;try{for(se.s();!(Ye=se.n()).done;){var Me=Ye.value;n.addFile(Me);}}catch(f){se.e(f);}finally{se.f();}}n.emit("addedfiles",K),te();});};m();}this.URL=window.URL!==null?window.URL:window.webkitURL;var y=Ae(this.events,!0),w;try{for(y.s();!(w=y.n()).done;){var N=w.value;this.on(N,this.options[N]);}}catch(te){y.e(te);}finally{y.f();}this.on("uploadprogress",function(){return n.updateTotalUploadProgress()}),this.on("removedfile",function(){return n.updateTotalUploadProgress()}),this.on("canceled",function(te){return n.emit("complete",te)}),this.on("complete",function(te){if(n.getAddedFiles().length===0&&n.getUploadingFiles().length===0&&n.getQueuedFiles().length===0)return setTimeout(function(){return n.emit("queuecomplete")},0)});var L=function(K){if(K.dataTransfer.types){for(var se=0;se<K.dataTransfer.types.length;se++)if(K.dataTransfer.types[se]==="Files")return !0}return !1},X=function(K){if(L(K))return K.stopPropagation(),K.preventDefault?K.preventDefault():K.returnValue=!1};return this.listeners=[{element:this.element,events:{dragstart:function(K){return n.emit("dragstart",K)},dragenter:function(K){return X(K),n.emit("dragenter",K)},dragover:function(K){var se;try{se=K.dataTransfer.effectAllowed;}catch(Ye){}return K.dataTransfer.dropEffect=se==="move"||se==="linkMove"?"move":"copy",X(K),n.emit("dragover",K)},dragleave:function(K){return n.emit("dragleave",K)},drop:function(K){return X(K),n.drop(K)},dragend:function(K){return n.emit("dragend",K)}}}],this.clickableElements.forEach(function(te){return n.listeners.push({element:te,events:{click:function(se){return (te!==n.element||se.target===n.element||b.elementInside(se.target,n.element.querySelector(".dz-message")))&&n.hiddenFileInput.click(),!0}}})}),this.enable(),this.options.init.call(this)}},{key:"destroy",value:function(){return this.disable(),this.removeAllFiles(!0),this.hiddenFileInput!=null&&this.hiddenFileInput.parentNode&&(this.hiddenFileInput.parentNode.removeChild(this.hiddenFileInput),this.hiddenFileInput=null),delete this.element.dropzone,b.instances.splice(b.instances.indexOf(this),1)}},{key:"updateTotalUploadProgress",value:function(){var n,m=0,y=0,w=this.getActiveFiles();if(w.length){var N=Ae(this.getActiveFiles(),!0),L;try{for(N.s();!(L=N.n()).done;){var X=L.value;m+=X.upload.bytesSent,y+=X.upload.total;}}catch(te){N.e(te);}finally{N.f();}n=100*m/y;}else n=100;return this.emit("totaluploadprogress",n,y,m)}},{key:"_getParamName",value:function(n){return typeof this.options.paramName=="function"?this.options.paramName(n):"".concat(this.options.paramName).concat(this.options.uploadMultiple?"[".concat(n,"]"):"")}},{key:"_renameFile",value:function(n){return typeof this.options.renameFile!="function"?n.name:this.options.renameFile(n)}},{key:"getFallbackForm",value:function(){var n,m;if(n=this.getExistingFallback())return n;var y='<div class="dz-fallback">';this.options.dictFallbackText&&(y+="<p>".concat(this.options.dictFallbackText,"</p>")),y+='<input type="file" name="'.concat(this._getParamName(0),'" ').concat(this.options.uploadMultiple?'multiple="multiple"':void 0,' /><input type="submit" value="Upload!"></div>');var w=b.createElement(y);return this.element.tagName!=="FORM"?(m=b.createElement('<form action="'.concat(this.options.url,'" enctype="multipart/form-data" method="').concat(this.options.method,'"></form>')),m.appendChild(w)):(this.element.setAttribute("enctype","multipart/form-data"),this.element.setAttribute("method",this.options.method)),m??w}},{key:"getExistingFallback",value:function(){for(var n=function(X){var te=Ae(X,!0),K;try{for(te.s();!(K=te.n()).done;){var se=K.value;if(/(^| )fallback($| )/.test(se.className))return se}}catch(Ye){te.e(Ye);}finally{te.f();}},m=0,y=["div","form"];m<y.length;m++){var w=y[m],N;if(N=n(this.element.getElementsByTagName(w)))return N}}},{key:"setupEventListeners",value:function(){return this.listeners.map(function(n){return (function(){var m=[];for(var y in n.events){var w=n.events[y];m.push(n.element.addEventListener(y,w,!1));}return m})()})}},{key:"removeEventListeners",value:function(){return this.listeners.map(function(n){return (function(){var m=[];for(var y in n.events){var w=n.events[y];m.push(n.element.removeEventListener(y,w,!1));}return m})()})}},{key:"disable",value:function(){var n=this;return this.clickableElements.forEach(function(m){return m.classList.remove("dz-clickable")}),this.removeEventListeners(),this.disabled=!0,this.files.map(function(m){return n.cancelUpload(m)})}},{key:"enable",value:function(){return delete this.disabled,this.clickableElements.forEach(function(n){return n.classList.add("dz-clickable")}),this.setupEventListeners()}},{key:"filesize",value:function(n){var m=0,y="b";if(n>0){for(var w=["tb","gb","mb","kb","b"],N=0;N<w.length;N++){var L=w[N],X=Math.pow(this.options.filesizeBase,4-N)/10;if(n>=X){m=n/Math.pow(this.options.filesizeBase,4-N),y=L;break}}m=Math.round(10*m)/10;}return "<strong>".concat(m,"</strong> ").concat(this.options.dictFileSizeUnits[y])}},{key:"_updateMaxFilesReachedClass",value:function(){return this.options.maxFiles!=null&&this.getAcceptedFiles().length>=this.options.maxFiles?(this.getAcceptedFiles().length===this.options.maxFiles&&this.emit("maxfilesreached",this.files),this.element.classList.add("dz-max-files-reached")):this.element.classList.remove("dz-max-files-reached")}},{key:"drop",value:function(n){if(n.dataTransfer){this.emit("drop",n);for(var m=[],y=0;y<n.dataTransfer.files.length;y++)m[y]=n.dataTransfer.files[y];if(m.length){var w=n.dataTransfer.items;w&&w.length&&w[0].webkitGetAsEntry!=null?this._addFilesFromItems(w):this.handleFiles(m);}this.emit("addedfiles",m);}}},{key:"paste",value:function(n){if(Ot(n?.clipboardData,function(y){return y.items})!=null){this.emit("paste",n);var m=n.clipboardData.items;if(m.length)return this._addFilesFromItems(m)}}},{key:"handleFiles",value:function(n){var m=Ae(n,!0),y;try{for(m.s();!(y=m.n()).done;){var w=y.value;this.addFile(w);}}catch(N){m.e(N);}finally{m.f();}}},{key:"_addFilesFromItems",value:function(n){var m=this;return (function(){var y=[],w=Ae(n,!0),N;try{for(w.s();!(N=w.n()).done;){var L=N.value,X;L.webkitGetAsEntry!=null&&(X=L.webkitGetAsEntry())?X.isFile?y.push(m.addFile(L.getAsFile())):X.isDirectory?y.push(m._addFilesFromDirectory(X,X.name)):y.push(void 0):L.getAsFile!=null&&(L.kind==null||L.kind==="file")?y.push(m.addFile(L.getAsFile())):y.push(void 0);}}catch(te){w.e(te);}finally{w.f();}return y})()}},{key:"_addFilesFromDirectory",value:function(n,m){var y=this,w=n.createReader(),N=function(te){return It(console,"log",function(K){return K.log(te)})},L=function X(){return w.readEntries(function(te){if(te.length>0){var K=Ae(te,!0),se;try{for(K.s();!(se=K.n()).done;){var Ye=se.value;Ye.isFile?Ye.file(function(Me){if(!(y.options.ignoreHiddenFiles&&Me.name.substring(0,1)==="."))return Me.fullPath="".concat(m,"/").concat(Me.name),y.addFile(Me)}):Ye.isDirectory&&y._addFilesFromDirectory(Ye,"".concat(m,"/").concat(Ye.name));}}catch(Me){K.e(Me);}finally{K.f();}X();}return null},N)};return L()}},{key:"accept",value:function(n,m){this.options.maxFilesize&&n.size>this.options.maxFilesize*1024*1024?m(this.options.dictFileTooBig.replace("{{filesize}}",Math.round(n.size/1024/10.24)/100).replace("{{maxFilesize}}",this.options.maxFilesize)):b.isValidFile(n,this.options.acceptedFiles)?this.options.maxFiles!=null&&this.getAcceptedFiles().length>=this.options.maxFiles?(m(this.options.dictMaxFilesExceeded.replace("{{maxFiles}}",this.options.maxFiles)),this.emit("maxfilesexceeded",n)):this.options.accept.call(this,n,m):m(this.options.dictInvalidFileType);}},{key:"addFile",value:function(n){var m=this;n.upload={uuid:b.uuidv4(),progress:0,total:n.size,bytesSent:0,filename:this._renameFile(n)},this.files.push(n),n.status=b.ADDED,this.emit("addedfile",n),this._enqueueThumbnail(n),this.accept(n,function(y){y?(n.accepted=!1,m._errorProcessing([n],y)):(n.accepted=!0,m.options.autoQueue&&m.enqueueFile(n)),m._updateMaxFilesReachedClass();});}},{key:"enqueueFiles",value:function(n){var m=Ae(n,!0),y;try{for(m.s();!(y=m.n()).done;){var w=y.value;this.enqueueFile(w);}}catch(N){m.e(N);}finally{m.f();}return null}},{key:"enqueueFile",value:function(n){var m=this;if(n.status===b.ADDED&&n.accepted===!0){if(n.status=b.QUEUED,this.options.autoProcessQueue)return setTimeout(function(){return m.processQueue()},0)}else throw new Error("This file can't be queued because it has already been processed or was rejected.")}},{key:"_enqueueThumbnail",value:function(n){var m=this;if(this.options.createImageThumbnails&&n.type.match(/image.*/)&&n.size<=this.options.maxThumbnailFilesize*1024*1024)return this._thumbnailQueue.push(n),setTimeout(function(){return m._processThumbnailQueue()},0)}},{key:"_processThumbnailQueue",value:function(){var n=this;if(!(this._processingThumbnail||this._thumbnailQueue.length===0)){this._processingThumbnail=!0;var m=this._thumbnailQueue.shift();return this.createThumbnail(m,this.options.thumbnailWidth,this.options.thumbnailHeight,this.options.thumbnailMethod,!0,function(y){return n.emit("thumbnail",m,y),n._processingThumbnail=!1,n._processThumbnailQueue()})}}},{key:"removeFile",value:function(n){if(n.status===b.UPLOADING&&this.cancelUpload(n),this.files=ta(this.files,n),this.emit("removedfile",n),this.files.length===0)return this.emit("reset")}},{key:"removeAllFiles",value:function(n){n==null&&(n=!1);var m=Ae(this.files.slice(),!0),y;try{for(m.s();!(y=m.n()).done;){var w=y.value;(w.status!==b.UPLOADING||n)&&this.removeFile(w);}}catch(N){m.e(N);}finally{m.f();}return null}},{key:"resizeImage",value:function(n,m,y,w,N){var L=this;return this.createThumbnail(n,m,y,w,!0,function(X,te){if(te==null)return N(n);var K=L.options.resizeMimeType;K==null&&(K=n.type);var se=te.toDataURL(K,L.options.resizeQuality);return (K==="image/jpeg"||K==="image/jpg")&&(se=Oa.restore(n.dataURL,se)),N(b.dataURItoBlob(se))})}},{key:"createThumbnail",value:function(n,m,y,w,N,L){var X=this,te=new FileReader;te.onload=function(){if(n.dataURL=te.result,n.type==="image/svg+xml"){L?.(te.result);return}X.createThumbnailFromUrl(n,m,y,w,N,L);},te.readAsDataURL(n);}},{key:"displayExistingFile",value:function(n,m,y,w){var N=this,L=arguments.length>4&&arguments[4]!==void 0?arguments[4]:!0;if(this.emit("addedfile",n),this.emit("complete",n),!L)this.emit("thumbnail",n,m),y&&y();else {var X=function(K){N.emit("thumbnail",n,K),y&&y();};n.dataURL=m,this.createThumbnailFromUrl(n,this.options.thumbnailWidth,this.options.thumbnailHeight,this.options.thumbnailMethod,this.options.fixOrientation,X,w);}}},{key:"createThumbnailFromUrl",value:function(n,m,y,w,N,L,X){var te=this,K=document.createElement("img");return X&&(K.crossOrigin=X),N=getComputedStyle(document.body).imageOrientation=="from-image"?!1:N,K.onload=function(){var se=function(Me){return Me(1)};return typeof EXIF<"u"&&EXIF!==null&&N&&(se=function(Me){return EXIF.getData(K,function(){return Me(EXIF.getTag(this,"Orientation"))})}),se(function(Ye){n.width=K.width,n.height=K.height;var Me=te.options.resize.call(te,n,m,y,w),f=document.createElement("canvas"),P=f.getContext("2d");switch(f.width=Me.trgWidth,f.height=Me.trgHeight,Ye>4&&(f.width=Me.trgHeight,f.height=Me.trgWidth),Ye){case 2:P.translate(f.width,0),P.scale(-1,1);break;case 3:P.translate(f.width,f.height),P.rotate(Math.PI);break;case 4:P.translate(0,f.height),P.scale(1,-1);break;case 5:P.rotate(.5*Math.PI),P.scale(1,-1);break;case 6:P.rotate(.5*Math.PI),P.translate(0,-f.width);break;case 7:P.rotate(.5*Math.PI),P.translate(f.height,-f.width),P.scale(-1,1);break;case 8:P.rotate(-.5*Math.PI),P.translate(-f.height,0);break}Ct(P,K,Me.srcX!=null?Me.srcX:0,Me.srcY!=null?Me.srcY:0,Me.srcWidth,Me.srcHeight,Me.trgX!=null?Me.trgX:0,Me.trgY!=null?Me.trgY:0,Me.trgWidth,Me.trgHeight);var _=f.toDataURL("image/png");if(L!=null)return L(_,f)})},L!=null&&(K.onerror=L),K.src=n.dataURL}},{key:"processQueue",value:function(){var n=this.options.parallelUploads,m=this.getUploadingFiles().length,y=m;if(!(m>=n)){var w=this.getQueuedFiles();if(w.length>0){if(this.options.uploadMultiple)return this.processFiles(w.slice(0,n-m));for(;y<n;){if(!w.length)return;this.processFile(w.shift()),y++;}}}}},{key:"processFile",value:function(n){return this.processFiles([n])}},{key:"processFiles",value:function(n){var m=Ae(n,!0),y;try{for(m.s();!(y=m.n()).done;){var w=y.value;w.processing=!0,w.status=b.UPLOADING,this.emit("processing",w);}}catch(N){m.e(N);}finally{m.f();}return this.options.uploadMultiple&&this.emit("processingmultiple",n),this.uploadFiles(n)}},{key:"_getFilesWithXhr",value:function(n){var m;return m=this.files.filter(function(y){return y.xhr===n}).map(function(y){return y})}},{key:"cancelUpload",value:function(n){if(n.status===b.UPLOADING){var m=this._getFilesWithXhr(n.xhr),y=Ae(m,!0),w;try{for(y.s();!(w=y.n()).done;){var N=w.value;N.status=b.CANCELED;}}catch(K){y.e(K);}finally{y.f();}typeof n.xhr<"u"&&n.xhr.abort();var L=Ae(m,!0),X;try{for(L.s();!(X=L.n()).done;){var te=X.value;this.emit("canceled",te);}}catch(K){L.e(K);}finally{L.f();}this.options.uploadMultiple&&this.emit("canceledmultiple",m);}else (n.status===b.ADDED||n.status===b.QUEUED)&&(n.status=b.CANCELED,this.emit("canceled",n),this.options.uploadMultiple&&this.emit("canceledmultiple",[n]));if(this.options.autoProcessQueue)return this.processQueue()}},{key:"resolveOption",value:function(n){if(typeof n=="function"){for(var m=arguments.length,y=new Array(m>1?m-1:0),w=1;w<m;w++)y[w-1]=arguments[w];return n.apply(this,y)}return n}},{key:"uploadFile",value:function(n){return this.uploadFiles([n])}},{key:"uploadFiles",value:function(n){var m=this;this._transformFiles(n,function(y){if(m.options.chunking){var w=y[0];n[0].upload.chunked=m.options.chunking&&(m.options.forceChunking||w.size>m.options.chunkSize),n[0].upload.totalChunkCount=Math.ceil(w.size/m.options.chunkSize);}if(n[0].upload.chunked){var N=n[0],L=y[0],X=0;N.upload.chunks=[];var te=function(){for(var f=0;N.upload.chunks[f]!==void 0;)f++;if(!(f>=N.upload.totalChunkCount)){X++;var P=f*m.options.chunkSize,_=Math.min(P+m.options.chunkSize,L.size),W={name:m._getParamName(0),data:L.webkitSlice?L.webkitSlice(P,_):L.slice(P,_),filename:N.upload.filename,chunkIndex:f};N.upload.chunks[f]={file:N,index:f,dataBlock:W,status:b.UPLOADING,progress:0,retries:0},m._uploadData(n,[W]);}};if(N.upload.finishedChunkUpload=function(Me,f){var P=!0;Me.status=b.SUCCESS,Me.dataBlock=null,Me.xhr=null;for(var _=0;_<N.upload.totalChunkCount;_++){if(N.upload.chunks[_]===void 0)return te();N.upload.chunks[_].status!==b.SUCCESS&&(P=!1);}P&&m.options.chunksUploaded(N,function(){m._finished(n,f,null);});},m.options.parallelChunkUploads)for(var K=0;K<N.upload.totalChunkCount;K++)te();else te();}else {for(var se=[],Ye=0;Ye<n.length;Ye++)se[Ye]={name:m._getParamName(Ye),data:y[Ye],filename:n[Ye].upload.filename};m._uploadData(n,se);}});}},{key:"_getChunk",value:function(n,m){for(var y=0;y<n.upload.totalChunkCount;y++)if(n.upload.chunks[y]!==void 0&&n.upload.chunks[y].xhr===m)return n.upload.chunks[y]}},{key:"_uploadData",value:function(n,m){var y=this,w=new XMLHttpRequest,N=Ae(n,!0),L;try{for(N.s();!(L=N.n()).done;){var X=L.value;X.xhr=w;}}catch(Ge){N.e(Ge);}finally{N.f();}n[0].upload.chunked&&(n[0].upload.chunks[m[0].chunkIndex].xhr=w);var te=this.resolveOption(this.options.method,n),K=this.resolveOption(this.options.url,n);w.open(te,K,!0);var se=this.resolveOption(this.options.timeout,n);se&&(w.timeout=this.resolveOption(this.options.timeout,n)),w.withCredentials=!!this.options.withCredentials,w.onload=function(Ge){y._finishedUploading(n,w,Ge);},w.ontimeout=function(){y._handleUploadError(n,w,"Request timedout after ".concat(y.options.timeout/1e3," seconds"));},w.onerror=function(){y._handleUploadError(n,w);};var Ye=w.upload!=null?w.upload:w;Ye.onprogress=function(Ge){return y._updateFilesUploadProgress(n,w,Ge)};var Me={Accept:"application/json","Cache-Control":"no-cache","X-Requested-With":"XMLHttpRequest"};this.options.headers&&b.extend(Me,this.options.headers);for(var f in Me){var P=Me[f];P&&w.setRequestHeader(f,P);}var _=new FormData;if(this.options.params){var W=this.options.params;typeof W=="function"&&(W=W.call(this,n,w,n[0].upload.chunked?this._getChunk(n[0],w):null));for(var ee in W){var Ee=W[ee];if(Array.isArray(Ee))for(var me=0;me<Ee.length;me++)_.append(ee,Ee[me]);else _.append(ee,Ee);}}var Ne=Ae(n,!0),Ve;try{for(Ne.s();!(Ve=Ne.n()).done;){var Xe=Ve.value;this.emit("sending",Xe,w,_);}}catch(Ge){Ne.e(Ge);}finally{Ne.f();}this.options.uploadMultiple&&this.emit("sendingmultiple",n,w,_),this._addFormElementData(_);for(var pt=0;pt<m.length;pt++){var Q=m[pt];_.append(Q.name,Q.data,Q.filename);}this.submitRequest(w,_,n);}},{key:"_transformFiles",value:function(n,m){for(var y=this,w=[],N=0,L=function(K){y.options.transformFile.call(y,n[K],function(se){w[K]=se,++N===n.length&&m(w);});},X=0;X<n.length;X++)L(X);}},{key:"_addFormElementData",value:function(n){if(this.element.tagName==="FORM"){var m=Ae(this.element.querySelectorAll("input, textarea, select, button"),!0),y;try{for(m.s();!(y=m.n()).done;){var w=y.value,N=w.getAttribute("name"),L=w.getAttribute("type");if(L&&(L=L.toLowerCase()),!(typeof N>"u"||N===null))if(w.tagName==="SELECT"&&w.hasAttribute("multiple")){var X=Ae(w.options,!0),te;try{for(X.s();!(te=X.n()).done;){var K=te.value;K.selected&&n.append(N,K.value);}}catch(se){X.e(se);}finally{X.f();}}else (!L||L!=="checkbox"&&L!=="radio"||w.checked)&&n.append(N,w.value);}}catch(se){m.e(se);}finally{m.f();}}}},{key:"_updateFilesUploadProgress",value:function(n,m,y){if(n[0].upload.chunked){var X=n[0],te=this._getChunk(X,m);y?(te.progress=100*y.loaded/y.total,te.total=y.total,te.bytesSent=y.loaded):(te.progress=100,te.bytesSent=te.total),X.upload.progress=0,X.upload.total=0,X.upload.bytesSent=0;for(var K=0;K<X.upload.totalChunkCount;K++)X.upload.chunks[K]&&typeof X.upload.chunks[K].progress<"u"&&(X.upload.progress+=X.upload.chunks[K].progress,X.upload.total+=X.upload.chunks[K].total,X.upload.bytesSent+=X.upload.chunks[K].bytesSent);X.upload.progress=X.upload.progress/X.upload.totalChunkCount,this.emit("uploadprogress",X,X.upload.progress,X.upload.bytesSent);}else {var w=Ae(n,!0),N;try{for(w.s();!(N=w.n()).done;){var L=N.value;L.upload.total&&L.upload.bytesSent&&L.upload.bytesSent==L.upload.total||(y?(L.upload.progress=100*y.loaded/y.total,L.upload.total=y.total,L.upload.bytesSent=y.loaded):(L.upload.progress=100,L.upload.bytesSent=L.upload.total),this.emit("uploadprogress",L,L.upload.progress,L.upload.bytesSent));}}catch(se){w.e(se);}finally{w.f();}}}},{key:"_finishedUploading",value:function(n,m,y){var w;if(n[0].status!==b.CANCELED&&m.readyState===4){if(m.responseType!=="arraybuffer"&&m.responseType!=="blob"&&(w=m.responseText,m.getResponseHeader("content-type")&&~m.getResponseHeader("content-type").indexOf("application/json")))try{w=JSON.parse(w);}catch(N){y=N,w="Invalid JSON response from server.";}this._updateFilesUploadProgress(n,m),200<=m.status&&m.status<300?n[0].upload.chunked?n[0].upload.finishedChunkUpload(this._getChunk(n[0],m),w):this._finished(n,w,y):this._handleUploadError(n,m,w);}}},{key:"_handleUploadError",value:function(n,m,y){if(n[0].status!==b.CANCELED){if(n[0].upload.chunked&&this.options.retryChunks){var w=this._getChunk(n[0],m);if(w.retries++<this.options.retryChunksLimit){this._uploadData(n,[w.dataBlock]);return}else console.warn("Retried this chunk too often. Giving up.");}this._errorProcessing(n,y||this.options.dictResponseError.replace("{{statusCode}}",m.status),m);}}},{key:"submitRequest",value:function(n,m,y){if(n.readyState!=1){console.warn("Cannot send this request because the XMLHttpRequest.readyState is not OPENED.");return}n.send(m);}},{key:"_finished",value:function(n,m,y){var w=Ae(n,!0),N;try{for(w.s();!(N=w.n()).done;){var L=N.value;L.status=b.SUCCESS,this.emit("success",L,m,y),this.emit("complete",L);}}catch(X){w.e(X);}finally{w.f();}if(this.options.uploadMultiple&&(this.emit("successmultiple",n,m,y),this.emit("completemultiple",n)),this.options.autoProcessQueue)return this.processQueue()}},{key:"_errorProcessing",value:function(n,m,y){var w=Ae(n,!0),N;try{for(w.s();!(N=w.n()).done;){var L=N.value;L.status=b.ERROR,this.emit("error",L,m,y),this.emit("complete",L);}}catch(X){w.e(X);}finally{w.f();}if(this.options.uploadMultiple&&(this.emit("errormultiple",n,m,y),this.emit("completemultiple",n)),this.options.autoProcessQueue)return this.processQueue()}}],[{key:"initClass",value:function(){this.prototype.Emitter=ae,this.prototype.events=["drop","dragstart","dragend","dragenter","dragover","dragleave","addedfile","addedfiles","removedfile","thumbnail","error","errormultiple","processing","processingmultiple","uploadprogress","totaluploadprogress","sending","sendingmultiple","success","successmultiple","canceled","canceledmultiple","complete","completemultiple","reset","maxfilesexceeded","maxfilesreached","queuecomplete"],this.prototype._thumbnailQueue=[],this.prototype._processingThumbnail=!1;}},{key:"extend",value:function(n){for(var m=arguments.length,y=new Array(m>1?m-1:0),w=1;w<m;w++)y[w-1]=arguments[w];for(var N=0,L=y;N<L.length;N++){var X=L[N];for(var te in X){var K=X[te];n[te]=K;}}return n}},{key:"uuidv4",value:function(){return "xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx".replace(/[xy]/g,function(n){var m=Math.random()*16|0,y=n==="x"?m:m&3|8;return y.toString(16)})}}]),b})(ae);ve.initClass(),ve.version="5.9.3",ve.options={},ve.optionsForElement=function(T){if(T.getAttribute("id"))return ve.options[Ra(T.getAttribute("id"))]},ve.instances=[],ve.forElement=function(T){if(typeof T=="string"&&(T=document.querySelector(T)),T?.dropzone==null)throw new Error("No Dropzone found for given element. This is probably because you're trying to access it before Dropzone had the time to initialize. Use the `init` option to setup any additional observers on your Dropzone.");return T.dropzone},ve.autoDiscover=!0,ve.discover=function(){var T;if(document.querySelectorAll)T=document.querySelectorAll(".dropzone");else {T=[];var C=function(S){return (function(){var n=[],m=Ae(S,!0),y;try{for(m.s();!(y=m.n()).done;){var w=y.value;/(^| )dropzone($| )/.test(w.className)?n.push(T.push(w)):n.push(void 0);}}catch(N){m.e(N);}finally{m.f();}return n})()};C(document.getElementsByTagName("div")),C(document.getElementsByTagName("form"));}return (function(){var b=[],S=Ae(T,!0),n;try{for(S.s();!(n=S.n()).done;){var m=n.value;ve.optionsForElement(m)!==!1?b.push(new ve(m)):b.push(void 0);}}catch(y){S.e(y);}finally{S.f();}return b})()},ve.blockedBrowsers=[/opera.*(Macintosh|Windows Phone).*version\/12/i],ve.isBrowserSupported=function(){var T=!0;if(window.File&&window.FileReader&&window.FileList&&window.Blob&&window.FormData&&document.querySelector)if(!("classList"in document.createElement("a")))T=!1;else {ve.blacklistedBrowsers!==void 0&&(ve.blockedBrowsers=ve.blacklistedBrowsers);var C=Ae(ve.blockedBrowsers,!0),b;try{for(C.s();!(b=C.n()).done;){var S=b.value;if(S.test(navigator.userAgent)){T=!1;continue}}}catch(n){C.e(n);}finally{C.f();}}else T=!1;return T},ve.dataURItoBlob=function(T){for(var C=atob(T.split(",")[1]),b=T.split(",")[0].split(":")[1].split(";")[0],S=new ArrayBuffer(C.length),n=new Uint8Array(S),m=0,y=C.length,w=0<=y;w?m<=y:m>=y;w?m++:m--)n[m]=C.charCodeAt(m);return new Blob([S],{type:b})};var ta=function(C,b){return C.filter(function(S){return S!==b}).map(function(S){return S})},Ra=function(C){return C.replace(/[\-_](\w)/g,function(b){return b.charAt(1).toUpperCase()})};ve.createElement=function(T){var C=document.createElement("div");return C.innerHTML=T,C.childNodes[0]},ve.elementInside=function(T,C){if(T===C)return !0;for(;T=T.parentNode;)if(T===C)return !0;return !1},ve.getElement=function(T,C){var b;if(typeof T=="string"?b=document.querySelector(T):T.nodeType!=null&&(b=T),b==null)throw new Error("Invalid `".concat(C,"` option provided. Please provide a CSS selector or a plain HTML element."));return b},ve.getElements=function(T,C){var b,S;if(T instanceof Array){S=[];try{var n=Ae(T,!0),m;try{for(n.s();!(m=n.n()).done;)b=m.value,S.push(this.getElement(b,C));}catch(N){n.e(N);}finally{n.f();}}catch(N){S=null;}}else if(typeof T=="string"){S=[];var y=Ae(document.querySelectorAll(T),!0),w;try{for(y.s();!(w=y.n()).done;)b=w.value,S.push(b);}catch(N){y.e(N);}finally{y.f();}}else T.nodeType!=null&&(S=[T]);if(S==null||!S.length)throw new Error("Invalid `".concat(C,"` option provided. Please provide a CSS selector, a plain HTML element or a list of those."));return S},ve.confirm=function(T,C,b){if(window.confirm(T))return C();if(b!=null)return b()},ve.isValidFile=function(T,C){if(!C)return !0;C=C.split(",");var b=T.type,S=b.replace(/\/.*$/,""),n=Ae(C,!0),m;try{for(n.s();!(m=n.n()).done;){var y=m.value;if(y=y.trim(),y.charAt(0)==="."){if(T.name.toLowerCase().indexOf(y.toLowerCase(),T.name.length-y.length)!==-1)return !0}else if(/\/\*$/.test(y)){if(S===y.replace(/\/.*$/,""))return !0}else if(b===y)return !0}}catch(w){n.e(w);}finally{n.f();}return !1},typeof jQuery<"u"&&jQuery!==null&&(jQuery.fn.dropzone=function(T){return this.each(function(){return new ve(this,T)})}),ve.ADDED="added",ve.QUEUED="queued",ve.ACCEPTED=ve.QUEUED,ve.UPLOADING="uploading",ve.PROCESSING=ve.UPLOADING,ve.CANCELED="canceled",ve.ERROR="error",ve.SUCCESS="success";var aa=function(C){var b=C.naturalWidth,S=C.naturalHeight,n=document.createElement("canvas");n.width=1,n.height=S;var m=n.getContext("2d");m.drawImage(C,0,0);for(var y=m.getImageData(1,0,1,S),w=y.data,N=0,L=S,X=S;X>N;){var te=w[(X-1)*4+3];te===0?L=X:N=X,X=L+N>>1;}var K=X/S;return K===0?1:K},Ct=function(C,b,S,n,m,y,w,N,L,X){var te=aa(b);return C.drawImage(b,S,n,m,y,w,N,L,X/te)},Oa=(function(){function T(){ha(this,T);}return Ke(T,null,[{key:"initClass",value:function(){this.KEY_STR="ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/=";}},{key:"encode64",value:function(b){for(var S="",n=void 0,m=void 0,y="",w=void 0,N=void 0,L=void 0,X="",te=0;n=b[te++],m=b[te++],y=b[te++],w=n>>2,N=(n&3)<<4|m>>4,L=(m&15)<<2|y>>6,X=y&63,isNaN(m)?L=X=64:isNaN(y)&&(X=64),S=S+this.KEY_STR.charAt(w)+this.KEY_STR.charAt(N)+this.KEY_STR.charAt(L)+this.KEY_STR.charAt(X),n=m=y="",w=N=L=X="",te<b.length;);return S}},{key:"restore",value:function(b,S){if(!b.match("data:image/jpeg;base64,"))return S;var n=this.decode64(b.replace("data:image/jpeg;base64,","")),m=this.slice2Segments(n),y=this.exifManipulation(S,m);return "data:image/jpeg;base64,".concat(this.encode64(y))}},{key:"exifManipulation",value:function(b,S){var n=this.getExifArray(S),m=this.insertExif(b,n),y=new Uint8Array(m);return y}},{key:"getExifArray",value:function(b){for(var S=void 0,n=0;n<b.length;){if(S=b[n],S[0]===255&S[1]===225)return S;n++;}return []}},{key:"insertExif",value:function(b,S){var n=b.replace("data:image/jpeg;base64,",""),m=this.decode64(n),y=m.indexOf(255,3),w=m.slice(0,y),N=m.slice(y),L=w;return L=L.concat(S),L=L.concat(N),L}},{key:"slice2Segments",value:function(b){for(var S=0,n=[];;){var m;if(b[S]===255&b[S+1]===218)break;if(b[S]===255&b[S+1]===216)S+=2;else {m=b[S+2]*256+b[S+3];var y=S+m+2,w=b.slice(S,y);n.push(w),S=y;}if(S>b.length)break}return n}},{key:"decode64",value:function(b){var S="",n=void 0,m=void 0,y="",w=void 0,N=void 0,L=void 0,X="",te=0,K=[],se=/[^A-Za-z0-9\+\/\=]/g;for(se.exec(b)&&console.warn(`There were invalid base64 characters in the input text.
Valid base64 characters are A-Z, a-z, 0-9, '+', '/',and '='
Expect errors in decoding.`),b=b.replace(/[^A-Za-z0-9\+\/\=]/g,"");w=this.KEY_STR.indexOf(b.charAt(te++)),N=this.KEY_STR.indexOf(b.charAt(te++)),L=this.KEY_STR.indexOf(b.charAt(te++)),X=this.KEY_STR.indexOf(b.charAt(te++)),n=w<<2|N>>4,m=(N&15)<<4|L>>2,y=(L&3)<<6|X,K.push(n),L!==64&&K.push(m),X!==64&&K.push(y),n=m=y="",w=N=L=X="",te<b.length;);return K}}]),T})();Oa.initClass();var Wt=function(C,b){var S=!1,n=!0,m=C.document,y=m.documentElement,w=m.addEventListener?"addEventListener":"attachEvent",N=m.addEventListener?"removeEventListener":"detachEvent",L=m.addEventListener?"":"on",X=function K(se){if(!(se.type==="readystatechange"&&m.readyState!=="complete")&&((se.type==="load"?C:m)[N](L+se.type,K,!1),!S&&(S=!0)))return b.call(C,se.type||se)},te=function K(){try{y.doScroll("left");}catch(se){setTimeout(K,50);return}return X("poll")};if(m.readyState!=="complete"){if(m.createEventObject&&y.doScroll){try{n=!C.frameElement;}catch(K){}n&&te();}return m[w](L+"DOMContentLoaded",X,!1),m[w](L+"readystatechange",X,!1),C[w](L+"load",X,!1)}};ve._autoDiscoverFunction=function(){if(ve.autoDiscover)return ve.discover()},Wt(window,ve._autoDiscoverFunction);function Ot(T,C){return typeof T<"u"&&T!==null?C(T):void 0}function It(T,C,b){if(typeof T<"u"&&T!==null&&typeof T[C]=="function")return b(T,C)}window.Dropzone=ve;var Zt=ve;})(),U})()});});var Lr=`  import {Component, OnInit} from '@angular/core';
    import {FormControl, FormsModule, ReactiveFormsModule} from '@angular/forms';
    import {Observable} from 'rxjs';
    import {map, startWith} from 'rxjs/operators';
    import {AsyncPipe} from '@angular/common';
    import {MatAutocompleteModule} from '@angular/material/autocomplete';
    import {MatInputModule} from '@angular/material/input';
    import {MatFormFieldModule} from '@angular/material/form-field';

    /**
     * @title Highlight the first autocomplete option
     */
    @Component({
        selector: 'app-autocomplete',
        imports: [
            FormsModule,
            MatFormFieldModule,
            MatInputModule,
            MatAutocompleteModule,
            ReactiveFormsModule,
            AsyncPipe,
        ],
        templateUrl: './autocomplete.component.html'
    })
    export class AppAutocompleteComponent implements OnInit {

        firstControl = new FormControl('');
        firstoption: string[] = ['One', 'Two', 'Three'];
        filteredOptions: Observable<string[]>;

        ngOnInit() {
            // first option
            this.filteredOptions = this.firstControl.valueChanges.pipe(
              startWith(''),
              map((value) => this._filter(value || ''))
            );
        }

        private _filter(value: string): string[] {
            const filterValue = value.toLowerCase();

            return this.firstoption.filter((option) =>
            option.toLowerCase().includes(filterValue)
            );
        }
    }
`,_r=`  import {Component, OnInit, inject} from '@angular/core';
    import {FormBuilder, FormsModule, ReactiveFormsModule} from '@angular/forms';
    import {Observable} from 'rxjs';
    import {startWith, map} from 'rxjs/operators';
    import {AsyncPipe} from '@angular/common';
    import {MatAutocompleteModule} from '@angular/material/autocomplete';
    import {MatInputModule} from '@angular/material/input';
    import {MatFormFieldModule} from '@angular/material/form-field';

    // option group
    export interface StateGroup {
        letter: string;
        names: string[];
    }

    export const _filter = (opt: string[], value: string): string[] => {
        const filterValue = value.toLowerCase();

        return opt.filter((item) => item.toLowerCase().includes(filterValue));
    };

    /**
     * @title Option groups autocomplete
     */
    @Component({
        selector: 'app-autocomplete',
        imports: [
            FormsModule,
            ReactiveFormsModule,
            MatFormFieldModule,
            MatInputModule,
            MatAutocompleteModule,
            AsyncPipe,
        ],
        templateUrl: './autocomplete.component.html'
    })
    export class AppAutocompleteComponent implements OnInit {

        // option group
        stateForm = this._formBuilder.group({
        stateGroup: '',
        });
    
        stateGroups: StateGroup[] = [
        {
            letter: 'A',
            names: ['Alabama', 'Alaska', 'Arizona', 'Arkansas'],
        },
        {
            letter: 'C',
            names: ['California', 'Colorado', 'Connecticut'],
        },
        {
            letter: 'D',
            names: ['Delaware'],
        },
        {
            letter: 'F',
            names: ['Florida'],
        },
        {
            letter: 'G',
            names: ['Georgia'],
        },
        {
            letter: 'H',
            names: ['Hawaii'],
        },
        {
            letter: 'I',
            names: ['Idaho', 'Illinois', 'Indiana', 'Iowa'],
        },
        {
            letter: 'K',
            names: ['Kansas', 'Kentucky'],
        },
        {
            letter: 'L',
            names: ['Louisiana'],
        },
        {
            letter: 'M',
            names: [
            'Maine',
            'Maryland',
            'Massachusetts',
            'Michigan',
            'Minnesota',
            'Mississippi',
            'Missouri',
            'Montana',
            ],
        },
        {
            letter: 'N',
            names: [
            'Nebraska',
            'Nevada',
            'New Hampshire',
            'New Jersey',
            'New Mexico',
            'New York',
            'North Carolina',
            'North Dakota',
            ],
        },
        {
            letter: 'O',
            names: ['Ohio', 'Oklahoma', 'Oregon'],
        },
        {
            letter: 'P',
            names: ['Pennsylvania'],
        },
        {
            letter: 'R',
            names: ['Rhode Island'],
        },
        {
            letter: 'S',
            names: ['South Carolina', 'South Dakota'],
        },
        {
            letter: 'T',
            names: ['Tennessee', 'Texas'],
        },
        {
            letter: 'U',
            names: ['Utah'],
        },
        {
            letter: 'V',
            names: ['Vermont', 'Virginia'],
        },
        {
            letter: 'W',
            names: ['Washington', 'West Virginia', 'Wisconsin', 'Wyoming'],
        },
        ];

        stateGroupOptions: Observable<StateGroup[]>;

          ngOnInit() {
              // option group
              this.stateGroupOptions = this.stateForm
                .get('stateGroup')!
                .valueChanges.pipe(
                  startWith(''),
                  map((value) => this._filterGroup(value || ''))
                );
            }

            // option group
              private _filterGroup(value: string): StateGroup[] {
                if (value) {
                  return this.stateGroups
                    .map((group) => ({
                      letter: group.letter,
                      names: _filter(group.names, value),
                    }))
                    .filter((group) => group.names.length > 0);
                }
            
                return this.stateGroups;
              }
        
    }
`,zr=`  import {Component, OnInit} from '@angular/core';
    import {FormControl, FormsModule, ReactiveFormsModule} from '@angular/forms';
    import {Observable} from 'rxjs';
    import {map, startWith} from 'rxjs/operators';
    import {AsyncPipe} from '@angular/common';
    import {MatAutocompleteModule} from '@angular/material/autocomplete';
    import {MatInputModule} from '@angular/material/input';
    import {MatFormFieldModule} from '@angular/material/form-field';

    /**
     * @title Filter autocomplete
     */
    @Component({
        selector: 'app-autocomplete',
        imports: [
            FormsModule,
            MatFormFieldModule,
            MatInputModule,
            MatAutocompleteModule,
            ReactiveFormsModule,
            AsyncPipe,
        ],
        templateUrl: './autocomplete.component.html'
    })
    export class AppAutocompleteComponent implements OnInit {

        // filter option
        filterControl = new FormControl('');
        searchoption: string[] = ['One', 'Two', 'Three'];
        searchfilteredOptions: Observable<string[]>;

        ngOnInit() {
            // filter option
            this.searchfilteredOptions = this.filterControl.valueChanges.pipe(
                startWith(''),
                map((value) => this._searchfilter(value || ''))
            );
        }

        // filter option
        private _searchfilter(value: string): string[] {
            const searchfilterValue = value.toLowerCase();

            return this.searchoption.filter((searchoption) =>
            searchoption.toLowerCase().includes(searchfilterValue)
            );
        }
    }
`,Ur=`  import {Component} from '@angular/core';
    import {FormControl, FormsModule, ReactiveFormsModule} from '@angular/forms';
    import {Observable} from 'rxjs';
    import {map, startWith} from 'rxjs/operators';
    import {MatSlideToggleModule} from '@angular/material/slide-toggle';
    import {AsyncPipe} from '@angular/common';
    import {MatAutocompleteModule} from '@angular/material/autocomplete';
    import {MatInputModule} from '@angular/material/input';
    import {MatFormFieldModule} from '@angular/material/form-field';

    export interface State {
        flag: string;
        name: string;
        population: string;
    }

    /**
     * @title Autocomplete overview
     */
    @Component({
        selector: 'app-autocomplete',
        imports: [
            FormsModule,
            MatFormFieldModule,
            MatInputModule,
            MatAutocompleteModule,
            ReactiveFormsModule,
            MatSlideToggleModule,
            AsyncPipe,
        ],
        templateUrl: './autocomplete.component.html'
    })
    export class AppAutocompleteComponent implements OnInit {

        // state
          stateCtrl = new FormControl('');
          filteredStates: Observable<State[]>;
        
          states: State[] = [
            {
              name: 'Arkansas',
              population: '2.978M',
              // https://commons.wikimedia.org/wiki/File:Flag_of_Arkansas.svg
              flag: 'https://upload.wikimedia.org/wikipedia/commons/9/9d/Flag_of_Arkansas.svg',
            },
            {
              name: 'California',
              population: '39.14M',
              // https://commons.wikimedia.org/wiki/File:Flag_of_California.svg
              flag: 'https://upload.wikimedia.org/wikipedia/commons/0/01/Flag_of_California.svg',
            },
            {
              name: 'Florida',
              population: '20.27M',
              // https://commons.wikimedia.org/wiki/File:Flag_of_Florida.svg
              flag: 'https://upload.wikimedia.org/wikipedia/commons/f/f7/Flag_of_Florida.svg',
            },
            {
              name: 'Texas',
              population: '27.47M',
              // https://commons.wikimedia.org/wiki/File:Flag_of_Texas.svg
              flag: 'https://upload.wikimedia.org/wikipedia/commons/f/f7/Flag_of_Texas.svg',
            },
          ];
        
          constructor(private _formBuilder: FormBuilder) {
            this.filteredStates = this.stateCtrl.valueChanges.pipe(
              startWith(''),
              map((state) => (state ? this._filterStates(state) : this.states.slice()))
            );
          }
        
          private _filterStates(value: string): State[] {
            const filterValue = value.toLowerCase();
        
            return this.states.filter((state) =>
              state.name.toLowerCase().includes(filterValue)
            );
          }
    }
`;var Br=`  <form>
              <mat-form-field class="w-full" appearance="outline">
                <mat-label>Number</mat-label>
                <input type="text" placeholder="Pick one" aria-label="Number" matInput [formControl]="firstControl"
                  [matAutocomplete]="auto" />
                <mat-autocomplete autoActiveFirstOption #auto="matAutocomplete">
                  @for(firstoption of filteredOptions | async; track
                  firstoption) {
                  <mat-option [value]="firstoption">
                    {{ firstoption }}
                  </mat-option>
                  }
                </mat-autocomplete>
              </mat-form-field>
            </form>
`,Hr=`  <form [formGroup]="stateForm">
              <mat-form-field appearance="outline" class="w-full">
                <mat-label>States Group</mat-label>
                <input type="text" matInput formControlName="stateGroup" required [matAutocomplete]="autoGroup" />
                <mat-autocomplete #autoGroup="matAutocomplete">
                  @for(group of stateGroupOptions | async; track group) {
                  <mat-optgroup [label]="group.letter">
                    @for(name of group.names; track name) {
                    <mat-option [value]="name">
                      {{ name }}
                    </mat-option>
                    }
                  </mat-optgroup>
                  }
                </mat-autocomplete>
              </mat-form-field>
            </form>
`,Yr=`  <form>
              <mat-form-field class="w-full" appearance="outline">
                <mat-label>Number</mat-label>
                <input type="text" placeholder="Pick one" aria-label="Number" matInput [formControl]="filterControl"
                  [matAutocomplete]="auto3" />
                <mat-autocomplete #auto3="matAutocomplete">
                  @for(searchoption of searchfilteredOptions | async; track
                  searchoption) {
                  <mat-option [value]="searchoption">
                    {{ searchoption }}
                  </mat-option>
                  }
                </mat-autocomplete>
              </mat-form-field>
            </form>
`,Gr=`  <form>
              <mat-form-field class="w-full" appearance="outline">
                <mat-label>State</mat-label>
                <input matInput aria-label="State" [matAutocomplete]="auto2" [formControl]="stateCtrl" />
                <mat-autocomplete #auto2="matAutocomplete">
                  @for(state of filteredStates | async; track state.name) {
                  <mat-option [value]="state.name" class="flex items-center">
                    <img alt="" class="me-2" [src]="state.flag" height="25" />

                    <span>{{ state.name }}</span> |
                    <small>Population: {{ state.population }}</small>
                  </mat-option>
                  }
                </mat-autocomplete>
              </mat-form-field>

              <br />

              <mat-slide-toggle [checked]="stateCtrl.disabled" (change)="
                  stateCtrl.disabled ? stateCtrl.enable() : stateCtrl.disable()
                ">
                Disable Input?
              </mat-slide-toggle>
            </form>
`;var Lo=(O,ge)=>ge.name;function _o(O,ge){if(O&1&&(ya(0,"mat-option",16),FN(1),nf()),O&2){let E=ge.$implicit;aD("value",E),sS(),uf(" ",E," ");}}function zo(O,ge){if(O&1&&(ya(0,"mat-option",16),FN(1),nf()),O&2){let E=ge.$implicit;aD("value",E),sS(),uf(" ",E," ");}}function Uo(O,ge){if(O&1&&(ya(0,"mat-optgroup",23),UM(1,zo,2,2,"mat-option",16,HM),nf()),O&2){let E=ge.$implicit;aD("label",E.letter),sS(),$M(E.names);}}function Bo(O,ge){if(O&1&&(ya(0,"mat-option",16),FN(1),nf()),O&2){let E=ge.$implicit;aD("value",E),sS(),uf(" ",E," ");}}function Ho(O,ge){if(O&1&&(ya(0,"mat-option",25),cD(1,"img",27),ya(2,"span"),FN(3),nf(),FN(4," | "),ya(5,"small"),FN(6),nf()()),O&2){let E=ge.$implicit;aD("value",E.name),sS(),aD("src",E.flag,Iy),sS(2),VD(E.name),sS(3),uf("Population: ",E.population);}}var Yo=(O,ge)=>{let E=ge.toLowerCase();return O.filter(U=>U.toLowerCase().includes(E))},jr=(()=>{class O{constructor(E){this._formBuilder=E,this.codeForFirstAutocompleteOption=Br,this.codeForFirstAutocompleteOptionTs=Lr,this.codeForOptionGroup=Hr,this.codeForOptionGroupTs=_r,this.codeForFilter=Yr,this.codeForFilterTs=zr,this.codeForOverview=Gr,this.codeForOverviewTs=Ur,this.firstControl=new ht(""),this.firstoption=["One","Two","Three"],this.stateForm=this._formBuilder.group({stateGroup:""}),this.stateGroups=[{letter:"A",names:["Alabama","Alaska","Arizona","Arkansas"]},{letter:"C",names:["California","Colorado","Connecticut"]},{letter:"D",names:["Delaware"]},{letter:"F",names:["Florida"]},{letter:"G",names:["Georgia"]},{letter:"H",names:["Hawaii"]},{letter:"I",names:["Idaho","Illinois","Indiana","Iowa"]},{letter:"K",names:["Kansas","Kentucky"]},{letter:"L",names:["Louisiana"]},{letter:"M",names:["Maine","Maryland","Massachusetts","Michigan","Minnesota","Mississippi","Missouri","Montana"]},{letter:"N",names:["Nebraska","Nevada","New Hampshire","New Jersey","New Mexico","New York","North Carolina","North Dakota"]},{letter:"O",names:["Ohio","Oklahoma","Oregon"]},{letter:"P",names:["Pennsylvania"]},{letter:"R",names:["Rhode Island"]},{letter:"S",names:["South Carolina","South Dakota"]},{letter:"T",names:["Tennessee","Texas"]},{letter:"U",names:["Utah"]},{letter:"V",names:["Vermont","Virginia"]},{letter:"W",names:["Washington","West Virginia","Wisconsin","Wyoming"]}],this.filterControl=new ht(""),this.searchoption=["One","Two","Three"],this.stateCtrl=new ht(""),this.states=[{name:"Arkansas",population:"2.978M",flag:"https://upload.wikimedia.org/wikipedia/commons/9/9d/Flag_of_Arkansas.svg"},{name:"California",population:"39.14M",flag:"https://upload.wikimedia.org/wikipedia/commons/0/01/Flag_of_California.svg"},{name:"Florida",population:"20.27M",flag:"https://upload.wikimedia.org/wikipedia/commons/f/f7/Flag_of_Florida.svg"},{name:"Texas",population:"27.47M",flag:"https://upload.wikimedia.org/wikipedia/commons/f/f7/Flag_of_Texas.svg"}],this.filteredStates=this.stateCtrl.valueChanges.pipe(eh(""),Ce(U=>U?this._filterStates(U):this.states.slice()));}_filterStates(E){let U=E.toLowerCase();return this.states.filter(r=>r.name.toLowerCase().includes(U))}ngOnInit(){this.filteredOptions=this.firstControl.valueChanges.pipe(eh(""),Ce(E=>this._filter(E||""))),this.stateGroupOptions=this.stateForm.get("stateGroup").valueChanges.pipe(eh(""),Ce(E=>this._filterGroup(E||""))),this.searchfilteredOptions=this.filterControl.valueChanges.pipe(eh(""),Ce(E=>this._searchfilter(E||"")));}_filter(E){let U=E.toLowerCase();return this.firstoption.filter(r=>r.toLowerCase().includes(U))}_filterGroup(E){return E?this.stateGroups.map(U=>({letter:U.letter,names:Yo(U.names,E)})).filter(U=>U.names.length>0):this.stateGroups}_searchfilter(E){let U=E.toLowerCase();return this.searchoption.filter(r=>r.toLowerCase().includes(U))}static{this.\u0275fac=function(U){return new(U||O)(W(Wl))};}static{this.\u0275cmp=$_({type:O,selectors:[["app-autocomplete"]],decls:109,vars:29,consts:[["auto","matAutocomplete"],["autoGroup","matAutocomplete"],["auto3","matAutocomplete"],["auto2","matAutocomplete"],[1,"cardWithShadow","theme-card","mb-0!"],[1,"p-6"],[1,"mb-0"],[1,"border-t","border-border"],[1,"grid","grid-cols-12","gap-6"],[1,"col-span-12","lg:col-span-6"],[3,"isTitle"],["Ctitle",""],["output",""],["appearance","outline",1,"w-full"],["type","text","placeholder","Pick one","aria-label","Number","matInput","",3,"formControl","matAutocomplete"],["autoActiveFirstOption",""],[3,"value"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],[3,"formGroup"],["type","text","matInput","","formControlName","stateGroup","required","",3,"matAutocomplete"],[3,"label"],["matInput","","aria-label","State",3,"matAutocomplete","formControl"],[1,"flex","items-center",3,"value"],[3,"change","checked"],["alt","","height","25",1,"me-2",3,"src"]],template:function(U,r){if(U&1&&(ya(0,"mat-card",4)(1,"div",5)(2,"mat-card-title",6),FN(3,"Autocomplete"),nf()(),ya(4,"mat-card-content",7)(5,"div",8)(6,"div",9)(7,"app-code-view",10)(8,"h4",11),FN(9," First autocomplete option "),nf(),ya(10,"div",12)(11,"form")(12,"mat-form-field",13)(13,"mat-label"),FN(14,"Number"),nf(),cD(15,"input",14),t_(),ya(16,"mat-autocomplete",15,0),UM(18,_o,2,2,"mat-option",16,HM),sA(20,"async"),nf()()()(),ya(21,"div",17)(22,"pre"),FN(23,"              "),cD(24,"code",18),FN(25,`
            `),nf()(),ya(26,"div",19)(27,"pre"),FN(28,"              "),cD(29,"code",20),FN(30,`
            `),nf()()()(),ya(31,"div",9)(32,"app-code-view",10)(33,"h4",11),FN(34," Option Group "),nf(),ya(35,"div",12)(36,"form",21)(37,"mat-form-field",13)(38,"mat-label"),FN(39,"States Group"),nf(),cD(40,"input",22),t_(),ya(41,"mat-autocomplete",null,1),UM(43,Uo,3,1,"mat-optgroup",23,HM),sA(45,"async"),nf()()()(),ya(46,"div",17)(47,"pre"),FN(48,"              "),cD(49,"code",18),FN(50,`
            `),nf()(),ya(51,"div",19)(52,"pre"),FN(53,"              "),cD(54,"code",20),FN(55,`
            `),nf()()()(),ya(56,"div",9)(57,"app-code-view",10)(58,"h4",11),FN(59," Filter "),nf(),ya(60,"div",12)(61,"form")(62,"mat-form-field",13)(63,"mat-label"),FN(64,"Number"),nf(),cD(65,"input",14),t_(),ya(66,"mat-autocomplete",null,2),UM(68,Bo,2,2,"mat-option",16,HM),sA(70,"async"),nf()()()(),ya(71,"div",17)(72,"pre"),FN(73,"              "),cD(74,"code",18),FN(75,`
            `),nf()(),ya(76,"div",19)(77,"pre"),FN(78,"              "),cD(79,"code",20),FN(80,`
            `),nf()()()(),ya(81,"div",9)(82,"app-code-view",10)(83,"h4",11),FN(84," Overview "),nf(),ya(85,"div",12)(86,"form")(87,"mat-form-field",13)(88,"mat-label"),FN(89,"State"),nf(),cD(90,"input",24),t_(),ya(91,"mat-autocomplete",null,3),UM(93,Ho,7,4,"mat-option",25,Lo),sA(95,"async"),nf()(),cD(96,"br"),ya(97,"mat-slide-toggle",26),mD("change",function(){return r.stateCtrl.disabled?r.stateCtrl.enable():r.stateCtrl.disable()}),FN(98," Disable Input? "),nf()()(),ya(99,"div",17)(100,"pre"),FN(101,"              "),cD(102,"code",18),FN(103,`
            `),nf()(),ya(104,"div",19)(105,"pre"),FN(106,"              "),cD(107,"code",20),FN(108,`
            `),nf()()()()()()()),U&2){let v=dN(17),a=dN(42),o=dN(67),s=dN(92);sS(7),aD("isTitle",true),sS(8),aD("formControl",r.firstControl)("matAutocomplete",v),r_(),sS(3),$M(cA(20,21,r.filteredOptions)),sS(6),aD("highlight",r.codeForFirstAutocompleteOption),sS(5),aD("highlightAuto",r.codeForFirstAutocompleteOptionTs),sS(3),aD("isTitle",true),sS(4),aD("formGroup",r.stateForm),sS(4),aD("matAutocomplete",a),r_(),sS(3),$M(cA(45,23,r.stateGroupOptions)),sS(6),aD("highlight",r.codeForOptionGroup),sS(5),aD("highlightAuto",r.codeForOptionGroupTs),sS(3),aD("isTitle",true),sS(8),aD("formControl",r.filterControl)("matAutocomplete",o),r_(),sS(3),$M(cA(70,25,r.searchfilteredOptions)),sS(6),aD("highlight",r.codeForFilter),sS(5),aD("highlightAuto",r.codeForFilterTs),sS(3),aD("isTitle",true),sS(8),aD("matAutocomplete",s)("formControl",r.stateCtrl),r_(),sS(3),$M(cA(95,27,r.filteredStates)),sS(4),aD("checked",r.stateCtrl.disabled),sS(5),aD("highlight",r.codeForOverview),sS(5),aD("highlightAuto",r.codeForOverviewTs);}},dependencies:[Eg,vt,An$1,lh,qe,Oa,tr,Jp,Mt,Eb,Db,Mb,Vh,Oh,jo$1,Dh,Sh,ra,Ht,Ph,Tl,Ut,Ll,MI,oe,he,le,_,gx],encapsulation:2});}}return O})();var ea=`  import {Component} from '@angular/core';
    import {MatButtonModule} from '@angular/material/button';
    import {MatIconModule} from '@angular/material/icon';
    import { TablerIconComponent } from 'angular-tabler-icons';

    /**
     * @title Basic buttons
     */
    @Component({
        selector: 'app-button',
        imports: [MatButtonModule, MatIconModule, TablerIconComponent],
        templateUrl: './button.component.html'
    })
    export class AppButtonComponent {
        constructor() {}
    }
`,ja=`  import {Component} from '@angular/core';
    import {MatButtonToggleModule} from '@angular/material/button-toggle';
    import {MatIconModule} from '@angular/material/icon';
    import { FormControl, FormsModule, ReactiveFormsModule } from '@angular/forms';

    /**
     * @title Basic button-toggles
     */
    @Component({
        selector: 'app-button',
        imports: [MatButtonToggleModule, MatIconModule, FormsModule, ReactiveFormsModule],
        templateUrl: './button.component.html'
    })
    export class AppButtonComponent {
        constructor() {}
        
        //   reactive form
        fontStyleControl = new FormControl('');
        fontStyle?: string;
    }
`;var Vr=`  <div class="flex sm:flex-row! flex-col items-center justify-center gap-8">
              <button mat-button>Basic</button>
              <button mat-button disabled>Disabled</button>
              <a mat-button href="https://www.google.com/" target="_blank">Link</a>
            </div>
`,Wr=`  <div class="flex sm:flex-row! flex-col items-center justify-center gap-8">
              <button mat-raised-button>Basic</button>
              <button mat-raised-button disabled>Disabled</button>
              <a mat-raised-button href="https://www.google.com/" target="_blank">Link</a>
            </div>
`,Zr=`  <div class="flex sm:flex-row! flex-col items-center justify-center gap-2 flex-wrap">
              <button mat-stroked-button>Primary</button>
              <button mat-stroked-button class="border border-secondary! text-secondary">
                Secondary
              </button>
              <button mat-stroked-button class="border border-warning! text-warning">
                Warning
              </button>
              <button mat-stroked-button class="border border-error! text-error">
                Error
              </button>
              <button mat-stroked-button class="border border-success! text-success">
                Success
              </button>
              <button mat-stroked-button disabled>Disabled</button>
              <a mat-stroked-button href="https://www.google.com/" target="_blank">Link</a>
            </div>
`,Kr=`  <div class="flex sm:flex-row! flex-col items-center justify-center gap-2 flex-wrap">
              <button mat-flat-button>Primary</button>
              <button mat-flat-button class="bg-secondary text-white!">Secondary</button>
              <button mat-flat-button class="bg-warning text-white!">Warning</button>
              <button mat-flat-button class="bg-error text-white!">Error</button>
              <button mat-flat-button class="bg-success text-white!">Success</button>
              <button mat-flat-button disabled>Disabled</button>
              <a mat-flat-button href="https://www.google.com/" target="_blank">Link</a>
            </div>
`,$r=`  <div class="flex gap-8 justify-center">
              <button mat-icon-button class="flex" aria-label="Example icon button with a vertical three dot icon">
                <i-tabler name="home-2" class="size-5!"></i-tabler>
              </button>
              <button mat-icon-button color="primary" class="flex" aria-label="Example icon button with a home icon">
                <i-tabler name="adjustments-alt" class="size-5!"></i-tabler>
              </button>
              <button mat-icon-button color="accent" class="flex" aria-label="Example icon button with a menu icon">
                <i-tabler name="apps" class="size-5!"></i-tabler>
              </button>
              <button mat-icon-button color="warn" class="flex" aria-label="Example icon button with a heart icon">
                <i-tabler name="heart-filled" class="size-5!"></i-tabler>
              </button>
              <button mat-icon-button disabled class="flex"
                aria-label="Example icon button with a open in new tab icon">
                <i-tabler name="message-2" class="size-5!"></i-tabler>
              </button>
            </div>
`,Xr=`  <div class="flex sm:flex-row! flex-col items-center justify-center gap-8">
              <button mat-fab class="bg-primary text-white!" aria-label="Example icon button with a delete icon">
                <i-tabler name="trash"></i-tabler>
              </button>

              <button mat-fab class="bg-secondary text-white!" aria-label="Example icon button with a bookmark icon">
                <i-tabler name="bookmark"></i-tabler>
              </button>

              <button mat-fab class="bg-warning text-white!" aria-label="Example icon button with a home icon">
                <i-tabler name="home-2"></i-tabler>
              </button>

              <button mat-fab class="bg-error text-white!" aria-label="Example icon button with a heart icon">
                <i-tabler name="heart-filled"></i-tabler>
              </button>

              <button mat-fab class="bg-success text-white!" aria-label="Example icon button with a heart icon">
                <i-tabler name="access-point"></i-tabler>
              </button>

              <button mat-fab disabled aria-label="Example icon button with a heart icon">
                <i-tabler name="accessible"></i-tabler>
              </button>
            </div>
`,Qr=`  <div class="flex sm:flex-row! flex-col items-center justify-center gap-8">
              <button mat-mini-fab class="bg-primary text-white!" aria-label="Example icon button with a delete icon">
                <i-tabler class="size-5! flex" name="trash"></i-tabler>
              </button>

              <button mat-mini-fab class="bg-secondary text-white!"
                aria-label="Example icon button with a bookmark icon">
                <i-tabler class="size-5! flex" name="bookmark"></i-tabler>
              </button>

              <button mat-mini-fab class="bg-warning text-white!" aria-label="Example icon button with a home icon">
                <i-tabler class="size-5! flex" name="home-2"></i-tabler>
              </button>

              <button mat-mini-fab class="bg-error text-white!" aria-label="Example icon button with a home icon">
                <i-tabler class="size-5! flex" name="access-point"></i-tabler>
              </button>

              <button mat-mini-fab class="bg-success text-white!" aria-label="Example icon button with a home icon">
                <i-tabler class="size-5! flex" name="home-2"></i-tabler>
              </button>

              <button mat-mini-fab disabled aria-label="Example icon button with a heart icon">
                <i-tabler class="size-5! flex" name="accessible"></i-tabler>
              </button>
            </div>
`,Jr=`  <div class="flex sm:flex-row! flex-col items-center justify-center gap-8">
              <button mat-fab extended aria-label="Example icon button with a delete icon">
                <div class="flex items-center">
                  <i-tabler class="size-5! mr-1" name="trash"></i-tabler><span> Delete</span>
                </div>
              </button>

              <button mat-fab extended aria-label="Example icon button with a bookmark icon">
                <div class="flex items-center">
                  <i-tabler class="size-5! mr-1" name="bookmark"></i-tabler>
                  Bookmark
                </div>
              </button>

              <button mat-fab extended aria-label="Example icon button with a home icon">
                <div class="flex items-center">
                  <i-tabler class="size-5! mr-1" name="home-2"></i-tabler> Home
                </div>
              </button>

              <button mat-fab extended disabled aria-label="Example icon button with a heart icon">
                <div class="flex items-center">
                  <i-tabler class="size-5! mr-1" name="heart-filled"></i-tabler>
                  Heart
                </div>
              </button>
            </div>
`,qr=`  <mat-button-toggle-group name="fontStyle" aria-label="Font Style">
              <mat-button-toggle value="bold">Bold</mat-button-toggle>
              <mat-button-toggle value="italic">Italic</mat-button-toggle>
              <mat-button-toggle value="underline">Underline</mat-button-toggle>
            </mat-button-toggle-group>
`,en=`  <mat-button-toggle-group name="fontStyle" aria-label="Font Style" multiple>
              <mat-button-toggle value="flour">Flour</mat-button-toggle>
              <mat-button-toggle value="eggs">Eggs</mat-button-toggle>
              <mat-button-toggle value="sugar">Sugar</mat-button-toggle>
            </mat-button-toggle-group>
`,tn=`  <mat-button-toggle-group [formControl]="fontStyleControl" aria-label="Font Style">
              <mat-button-toggle value="bold">Bold</mat-button-toggle>
              <mat-button-toggle value="italic">Italic</mat-button-toggle>
              <mat-button-toggle value="underline">Underline</mat-button-toggle>
            </mat-button-toggle-group>
            <p class="text-sm font-semibold mt-3">
              Chosen value is : {{ fontStyleControl.value }}
            </p>
`,an=`  <mat-button-toggle-group #group="matButtonToggleGroup">
              <mat-button-toggle value="left" aria-label="Text align left">
                <mat-icon>format_align_left</mat-icon>
              </mat-button-toggle>
              <mat-button-toggle value="center" aria-label="Text align center">
                <mat-icon>format_align_center</mat-icon>
              </mat-button-toggle>
              <mat-button-toggle value="right" aria-label="Text align right">
                <mat-icon>format_align_right</mat-icon>
              </mat-button-toggle>
              <mat-button-toggle value="justify" disabled aria-label="Text align justify">
                <mat-icon>format_align_justify</mat-icon>
              </mat-button-toggle>
            </mat-button-toggle-group>
            <div class="text-sm font-semibold mt-3">
              Selected value: {{ group.value }}
            </div>
`;var rn=(()=>{class O{constructor(){this.codeForBasicButtons=Vr,this.codeForBasicButtonsTs=ea,this.codeForRaisedButtons=Wr,this.codeForRaisedButtonsTs=ea,this.codeForOutlinedButtons=Zr,this.codeForOutlinedButtonsTs=ea,this.codeForFlatButtons=Kr,this.codeForFlatButtonsTs=ea,this.codeForIconButtons=$r,this.codeForIconButtonsTs=ea,this.codeForFabButtons=Xr,this.codeForFabButtonsTs=ea,this.codeForMiniFabButtons=Qr,this.codeForMiniFabButtonsTs=ea,this.codeForExtendedFabButtons=Jr,this.codeForExtendedFabButtonsTs=ea,this.codeForBasicToggleButtons=qr,this.codeForBasicToggleButtonsTs=ja,this.codeForMultipleSelectToggleButtons=en,this.codeForMultipleSelectToggleButtonsTs=ja,this.codeForReactiveFormToggleButtons=tn,this.codeForReactiveFormToggleButtonsTs=ja,this.codeForExclusiveSelectionToggleButtons=an,this.codeForExclusiveSelectionToggleButtonsTs=ja,this.fontStyleControl=new ht("");}static{this.\u0275fac=function(U){return new(U||O)};}static{this.\u0275cmp=$_({type:O,selectors:[["app-button"]],decls:330,vars:39,consts:[["group","matButtonToggleGroup"],[1,"cardWithShadow","theme-card","mb-0!"],[1,"p-6"],[1,"mb-0"],[1,"border-t","border-border"],[1,"grid","grid-cols-12","gap-6"],[1,"col-span-12","lg:col-span-6"],[3,"isTitle"],["Ctitle",""],["output",""],[1,"flex","sm:flex-row!","flex-col","items-center","justify-center","gap-8"],["mat-button",""],["mat-button","","disabled",""],["mat-button","","href","https://www.google.com/","target","_blank"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["mat-raised-button",""],["mat-raised-button","","disabled",""],["mat-raised-button","","href","https://www.google.com/","target","_blank"],[1,"flex","sm:flex-row!","flex-col","items-center","justify-center","gap-2","flex-wrap"],["mat-stroked-button",""],["mat-stroked-button","",1,"border","border-secondary!","text-secondary"],["mat-stroked-button","",1,"border","border-warning!","text-warning"],["mat-stroked-button","",1,"border","border-error!","text-error"],["mat-stroked-button","",1,"border","border-success!","text-success"],["mat-stroked-button","","disabled",""],["mat-stroked-button","","href","https://www.google.com/","target","_blank"],["mat-flat-button",""],["mat-flat-button","",1,"bg-secondary","text-white!"],["mat-flat-button","",1,"bg-warning","text-white!"],["mat-flat-button","",1,"bg-error","text-white!"],["mat-flat-button","",1,"bg-success","text-white!"],["mat-flat-button","","disabled",""],["mat-flat-button","","href","https://www.google.com/","target","_blank"],[1,"flex","gap-8","justify-center"],["mat-icon-button","","aria-label","Example icon button with a vertical three dot icon",1,"flex"],["name","home-2",1,"size-5!"],["mat-icon-button","","color","primary","aria-label","Example icon button with a home icon",1,"flex"],["name","adjustments-alt",1,"size-5!"],["mat-icon-button","","color","accent","aria-label","Example icon button with a menu icon",1,"flex"],["name","apps",1,"size-5!"],["mat-icon-button","","color","warn","aria-label","Example icon button with a heart icon",1,"flex"],["name","heart-filled",1,"size-5!"],["mat-icon-button","","disabled","","aria-label","Example icon button with a open in new tab icon",1,"flex"],["name","message-2",1,"size-5!"],["mat-fab","","aria-label","Example icon button with a delete icon",1,"bg-primary","text-white!"],["name","trash"],["mat-fab","","aria-label","Example icon button with a bookmark icon",1,"bg-secondary","text-white!"],["name","bookmark"],["mat-fab","","aria-label","Example icon button with a home icon",1,"bg-warning","text-white!"],["name","home-2"],["mat-fab","","aria-label","Example icon button with a heart icon",1,"bg-error","text-white!"],["name","heart-filled"],["mat-fab","","aria-label","Example icon button with a heart icon",1,"bg-success","text-white!"],["name","access-point"],["mat-fab","","disabled","","aria-label","Example icon button with a heart icon"],["name","accessible"],["mat-mini-fab","","aria-label","Example icon button with a delete icon",1,"bg-primary","text-white!"],["name","trash",1,"size-5!","flex"],["mat-mini-fab","","aria-label","Example icon button with a bookmark icon",1,"bg-secondary","text-white!"],["name","bookmark",1,"size-5!","flex"],["mat-mini-fab","","aria-label","Example icon button with a home icon",1,"bg-warning","text-white!"],["name","home-2",1,"size-5!","flex"],["mat-mini-fab","","aria-label","Example icon button with a home icon",1,"bg-error","text-white!"],["name","access-point",1,"size-5!","flex"],["mat-mini-fab","","aria-label","Example icon button with a home icon",1,"bg-success","text-white!"],["mat-mini-fab","","disabled","","aria-label","Example icon button with a heart icon"],["name","accessible",1,"size-5!","flex"],["mat-fab","","extended","","aria-label","Example icon button with a delete icon"],[1,"flex","items-center"],["name","trash",1,"size-5!","me-1"],["mat-fab","","extended","","aria-label","Example icon button with a bookmark icon"],["name","bookmark",1,"size-5!","me-1"],["mat-fab","","extended","","aria-label","Example icon button with a home icon"],["name","home-2",1,"size-5!","me-1"],["mat-fab","","extended","","disabled","","aria-label","Example icon button with a heart icon"],["name","heart-filled",1,"size-5!","me-1"],["name","fontStyle","aria-label","Font Style"],["value","bold"],["value","italic"],["value","underline"],["name","fontStyle","aria-label","Font Style","multiple",""],["value","flour"],["value","eggs"],["value","sugar"],["aria-label","Font Style",3,"formControl"],[1,"text-sm","font-semibold","mt-3"],["value","left","aria-label","Text align left"],["value","center","aria-label","Text align center"],["value","right","aria-label","Text align right"],["value","justify","disabled","","aria-label","Text align justify"]],template:function(U,r){if(U&1&&(ya(0,"mat-card",1)(1,"div",2)(2,"mat-card-title",3),FN(3,"Buttons"),nf()(),ya(4,"mat-card-content",4)(5,"div",5)(6,"div",6)(7,"app-code-view",7)(8,"h4",8),FN(9," Basic "),nf(),ya(10,"div",9)(11,"div",10)(12,"button",11),FN(13,"Basic"),nf(),ya(14,"button",12),FN(15,"Disabled"),nf(),ya(16,"a",13),FN(17,"Link"),nf()()(),ya(18,"div",14)(19,"pre"),FN(20,"              "),cD(21,"code",15),FN(22,`
            `),nf()(),ya(23,"div",16)(24,"pre"),FN(25,"              "),cD(26,"code",17),FN(27,`
            `),nf()()()(),ya(28,"div",6)(29,"app-code-view",7)(30,"h4",8),FN(31," Raised "),nf(),ya(32,"div",9)(33,"div",10)(34,"button",18),FN(35,"Basic"),nf(),ya(36,"button",19),FN(37,"Disabled"),nf(),ya(38,"a",20),FN(39,"Link"),nf()()(),ya(40,"div",14)(41,"pre"),FN(42,"              "),cD(43,"code",15),FN(44,`
            `),nf()(),ya(45,"div",16)(46,"pre"),FN(47,"              "),cD(48,"code",17),FN(49,`
            `),nf()()()(),ya(50,"div",6)(51,"app-code-view",7)(52,"h4",8),FN(53," Outlined "),nf(),ya(54,"div",9)(55,"div",21)(56,"button",22),FN(57,"Primary"),nf(),ya(58,"button",23),FN(59," Secondary "),nf(),ya(60,"button",24),FN(61," Warning "),nf(),ya(62,"button",25),FN(63," Error "),nf(),ya(64,"button",26),FN(65," Success "),nf(),ya(66,"button",27),FN(67,"Disabled"),nf(),ya(68,"a",28),FN(69,"Link"),nf()()(),ya(70,"div",14)(71,"pre"),FN(72,"              "),cD(73,"code",15),FN(74,`
            `),nf()(),ya(75,"div",16)(76,"pre"),FN(77,"              "),cD(78,"code",17),FN(79,`
            `),nf()()()(),ya(80,"div",6)(81,"app-code-view",7)(82,"h4",8),FN(83," Flat "),nf(),ya(84,"div",9)(85,"div",21)(86,"button",29),FN(87,"Primary"),nf(),ya(88,"button",30),FN(89,"Secondary"),nf(),ya(90,"button",31),FN(91,"Warning"),nf(),ya(92,"button",32),FN(93,"Error"),nf(),ya(94,"button",33),FN(95,"Success"),nf(),ya(96,"button",34),FN(97,"Disabled"),nf(),ya(98,"a",35),FN(99,"Link"),nf()()(),ya(100,"div",14)(101,"pre"),FN(102,"              "),cD(103,"code",15),FN(104,`
            `),nf()(),ya(105,"div",16)(106,"pre"),FN(107,"              "),cD(108,"code",17),FN(109,`
            `),nf()()()(),ya(110,"div",6)(111,"app-code-view",7)(112,"h4",8),FN(113," Icon "),nf(),ya(114,"div",9)(115,"div",36)(116,"button",37),cD(117,"i-tabler",38),nf(),ya(118,"button",39),cD(119,"i-tabler",40),nf(),ya(120,"button",41),cD(121,"i-tabler",42),nf(),ya(122,"button",43),cD(123,"i-tabler",44),nf(),ya(124,"button",45),cD(125,"i-tabler",46),nf()()(),ya(126,"div",14)(127,"pre"),FN(128,"              "),cD(129,"code",15),FN(130,`
            `),nf()(),ya(131,"div",16)(132,"pre"),FN(133,"              "),cD(134,"code",17),FN(135,`
            `),nf()()()(),ya(136,"div",6)(137,"app-code-view",7)(138,"h4",8),FN(139," Fab "),nf(),ya(140,"div",9)(141,"div",10)(142,"button",47),cD(143,"i-tabler",48),nf(),ya(144,"button",49),cD(145,"i-tabler",50),nf(),ya(146,"button",51),cD(147,"i-tabler",52),nf(),ya(148,"button",53),cD(149,"i-tabler",54),nf(),ya(150,"button",55),cD(151,"i-tabler",56),nf(),ya(152,"button",57),cD(153,"i-tabler",58),nf()()(),ya(154,"div",14)(155,"pre"),FN(156,"              "),cD(157,"code",15),FN(158,`
            `),nf()(),ya(159,"div",16)(160,"pre"),FN(161,"              "),cD(162,"code",17),FN(163,`
            `),nf()()()(),ya(164,"div",6)(165,"app-code-view",7)(166,"h4",8),FN(167," Mini Fab "),nf(),ya(168,"div",9)(169,"div",10)(170,"button",59),cD(171,"i-tabler",60),nf(),ya(172,"button",61),cD(173,"i-tabler",62),nf(),ya(174,"button",63),cD(175,"i-tabler",64),nf(),ya(176,"button",65),cD(177,"i-tabler",66),nf(),ya(178,"button",67),cD(179,"i-tabler",64),nf(),ya(180,"button",68),cD(181,"i-tabler",69),nf()()(),ya(182,"div",14)(183,"pre"),FN(184,"              "),cD(185,"code",15),FN(186,`
            `),nf()(),ya(187,"div",16)(188,"pre"),FN(189,"              "),cD(190,"code",17),FN(191,`
            `),nf()()()(),ya(192,"div",6)(193,"app-code-view",7)(194,"h4",8),FN(195," Extended Fab "),nf(),ya(196,"div",9)(197,"div",10)(198,"button",70)(199,"div",71),cD(200,"i-tabler",72),ya(201,"span"),FN(202," Delete"),nf()()(),ya(203,"button",73)(204,"div",71),cD(205,"i-tabler",74),FN(206," Bookmark "),nf()(),ya(207,"button",75)(208,"div",71),cD(209,"i-tabler",76),FN(210," Home "),nf()(),ya(211,"button",77)(212,"div",71),cD(213,"i-tabler",78),FN(214," Heart "),nf()()()(),ya(215,"div",14)(216,"pre"),FN(217,"              "),cD(218,"code",15),FN(219,`
            `),nf()(),ya(220,"div",16)(221,"pre"),FN(222,"              "),cD(223,"code",17),FN(224,`
            `),nf()()()()()()(),ya(225,"mat-card",1)(226,"div",2)(227,"mat-card-title",3),FN(228,"Button Toggle"),nf()(),ya(229,"mat-card-content",4)(230,"div",5)(231,"div",6)(232,"app-code-view",7)(233,"h4",8),FN(234," Basic "),nf(),ya(235,"div",9)(236,"mat-button-toggle-group",79)(237,"mat-button-toggle",80),FN(238,"Bold"),nf(),ya(239,"mat-button-toggle",81),FN(240,"Italic"),nf(),ya(241,"mat-button-toggle",82),FN(242,"Underline"),nf()()(),ya(243,"div",14)(244,"pre"),FN(245,"              "),cD(246,"code",15),FN(247,`
            `),nf()(),ya(248,"div",16)(249,"pre"),FN(250,"              "),cD(251,"code",17),FN(252,`
            `),nf()()()(),ya(253,"div",6)(254,"app-code-view",7)(255,"h4",8),FN(256," Multiple Select "),nf(),ya(257,"div",9)(258,"mat-button-toggle-group",83)(259,"mat-button-toggle",84),FN(260,"Flour"),nf(),ya(261,"mat-button-toggle",85),FN(262,"Eggs"),nf(),ya(263,"mat-button-toggle",86),FN(264,"Sugar"),nf()()(),ya(265,"div",14)(266,"pre"),FN(267,"              "),cD(268,"code",15),FN(269,`
            `),nf()(),ya(270,"div",16)(271,"pre"),FN(272,"              "),cD(273,"code",17),FN(274,`
            `),nf()()()(),ya(275,"div",6)(276,"app-code-view",7)(277,"h4",8),FN(278," Reactive Form "),nf(),ya(279,"div",9)(280,"mat-button-toggle-group",87)(281,"mat-button-toggle",80),FN(282,"Bold"),nf(),ya(283,"mat-button-toggle",81),FN(284,"Italic"),nf(),ya(285,"mat-button-toggle",82),FN(286,"Underline"),nf()(),t_(),ya(287,"p",88),FN(288),nf()(),ya(289,"div",14)(290,"pre"),FN(291,"              "),cD(292,"code",15),FN(293,`
            `),nf()(),ya(294,"div",16)(295,"pre"),FN(296,"              "),cD(297,"code",17),FN(298,`
            `),nf()()()(),ya(299,"div",6)(300,"app-code-view",7)(301,"h4",8),FN(302," Exclusive selection "),nf(),ya(303,"div",9)(304,"mat-button-toggle-group",null,0)(306,"mat-button-toggle",89)(307,"mat-icon"),FN(308,"format_align_left"),nf()(),ya(309,"mat-button-toggle",90)(310,"mat-icon"),FN(311,"format_align_center"),nf()(),ya(312,"mat-button-toggle",91)(313,"mat-icon"),FN(314,"format_align_right"),nf()(),ya(315,"mat-button-toggle",92)(316,"mat-icon"),FN(317,"format_align_justify"),nf()()(),ya(318,"div",88),FN(319),nf()(),ya(320,"div",14)(321,"pre"),FN(322,"              "),cD(323,"code",15),FN(324,`
            `),nf()(),ya(325,"div",16)(326,"pre"),FN(327,"              "),cD(328,"code",17),FN(329,`
            `),nf()()()()()()()),U&2){let v=dN(305);sS(7),aD("isTitle",true),sS(14),aD("highlight",r.codeForBasicButtons),sS(5),aD("highlightAuto",r.codeForBasicButtonsTs),sS(3),aD("isTitle",true),sS(14),aD("highlight",r.codeForRaisedButtons),sS(5),aD("highlightAuto",r.codeForRaisedButtonsTs),sS(3),aD("isTitle",true),sS(22),aD("highlight",r.codeForOutlinedButtons),sS(5),aD("highlightAuto",r.codeForOutlinedButtonsTs),sS(3),aD("isTitle",true),sS(22),aD("highlight",r.codeForFlatButtons),sS(5),aD("highlightAuto",r.codeForFlatButtonsTs),sS(3),aD("isTitle",true),sS(18),aD("highlight",r.codeForIconButtons),sS(5),aD("highlightAuto",r.codeForIconButtonsTs),sS(3),aD("isTitle",true),sS(20),aD("highlight",r.codeForFabButtons),sS(5),aD("highlightAuto",r.codeForFabButtonsTs),sS(3),aD("isTitle",true),sS(20),aD("highlight",r.codeForMiniFabButtons),sS(5),aD("highlightAuto",r.codeForMiniFabButtonsTs),sS(3),aD("isTitle",true),sS(25),aD("highlight",r.codeForExtendedFabButtons),sS(5),aD("highlightAuto",r.codeForExtendedFabButtonsTs),sS(9),aD("isTitle",true),sS(14),aD("highlight",r.codeForBasicToggleButtons),sS(5),aD("highlightAuto",r.codeForBasicToggleButtonsTs),sS(3),aD("isTitle",true),sS(14),aD("highlight",r.codeForMultipleSelectToggleButtons),sS(5),aD("highlightAuto",r.codeForMultipleSelectToggleButtonsTs),sS(3),aD("isTitle",true),sS(4),aD("formControl",r.fontStyleControl),r_(),sS(8),uf(" Chosen value is : ",r.fontStyleControl.value," "),sS(4),aD("highlight",r.codeForReactiveFormToggleButtons),sS(5),aD("highlightAuto",r.codeForReactiveFormToggleButtonsTs),sS(3),aD("isTitle",true),sS(19),uf(" Selected value: ",v.value," "),sS(4),aD("highlight",r.codeForExclusiveSelectionToggleButtons),sS(5),aD("highlightAuto",r.codeForExclusiveSelectionToggleButtonsTs);}},dependencies:[Vh,Dh,Ph,Tl,Eg,Eb,Db,Mb,Kf,Zf,Ad,Xf,bl,fr,ka,S,oe,he,le,_],encapsulation:2});}}return O})();var nn=`  import {ChangeDetectionStrategy, Component, computed, signal} from '@angular/core';
    import { ThemePalette } from '@angular/material/core';
    import { FormBuilder, FormsModule, ReactiveFormsModule } from '@angular/forms';
    import { CommonModule } from '@angular/common';

    export interface Task {
        name: string;
        completed: boolean;
        subtasks?: Task[];
    }

    /**
     * @title Basic checkboxes
     */
    @Component({
        selector: 'app-checkbox',
        imports: [MaterialModule, FormsModule, ReactiveFormsModule, CommonModule],
        changeDetection: ChangeDetectionStrategy.OnPush,
        templateUrl: './checkbox.component.html'
    })
    export class AppCheckboxComponent {
        readonly task = signal<Task>({
            name: 'Parent task',
            completed: false,
            subtasks: [
            {name: 'Child task 1', completed: false},
            {name: 'Child task 2', completed: false},
            {name: 'Child task 3', completed: false},
            ],
        });

        readonly partiallyComplete = computed(() => {
            const task = this.task();
            if (!task.subtasks) {
            return false;
            }
            return task.subtasks.some(t => t.completed) && !task.subtasks.every(t => t.completed);
        });

        update(completed: boolean, index?: number) {
            this.task.update(task => {
            if (index === undefined) {
                task.completed = completed;
                task.subtasks?.forEach(t => (t.completed = completed));
            } else {
                task.subtasks![index].completed = completed;
                task.completed = task.subtasks?.every(t => t.completed) ?? true;
            }
            return {...task};
            });
        }
    }
`,on=`  import {Component} from '@angular/core';
    import { ThemePalette } from '@angular/material/core';
    import { FormBuilder, FormsModule, ReactiveFormsModule } from '@angular/forms';
    import { CommonModule } from '@angular/common';

    /**
     * @title Configurable checkbox
     */
    @Component({
        selector: 'app-checkbox',
        imports: [MaterialModule, FormsModule, ReactiveFormsModule, CommonModule],
        templateUrl: './checkbox.component.html'
    })
    export class AppCheckboxComponent {
        constructor() {}

        checked = false;
        indeterminate = false;
        labelPosition: 'before' | 'after' = 'after';
        disabled = false;
    }
`,ln=`  import {Component} from '@angular/core';
    import { ThemePalette } from '@angular/material/core';
    import { FormBuilder, FormsModule, ReactiveFormsModule } from '@angular/forms';
    import { CommonModule } from '@angular/common';

    /**
     * @title Configurable checkbox
     */
    @Component({
        selector: 'app-checkbox',
        imports: [MaterialModule, FormsModule, ReactiveFormsModule, CommonModule],
        templateUrl: './checkbox.component.html'
    })
    export class AppCheckboxComponent {
        constructor() {}

        toppings = this._formBuilder.group({
            pepperoni: false,
            extracheese: false,
            mushroom: false,
        });
    }
`;var sn=`  <section class="example-section">
          <mat-checkbox class="example-margin">Check me!</mat-checkbox>
          <mat-checkbox class="example-margin" [disabled]="true">Disabled</mat-checkbox>
        </section>
        
        <section class="example-section">
          <span class="example-list-section">
            <mat-checkbox
              class="example-margin"
              [checked]="task().completed"
              [indeterminate]="partiallyComplete()"
              (change)="update($event.checked)"
            >
              {{task().name}}
            </mat-checkbox>
          </span>
          <span class="example-list-section">
            <div class="ml-6">
              @for (subtask of task().subtasks; track subtask; let i = $index) {
                <div>
                  <mat-checkbox [checked]="subtask.completed" (change)="update($event.checked, i)">
                    {{subtask.name}}
                  </mat-checkbox>
                </div>
              }
            </div>
          </span>
        </section>

`,mn=`  <div>
          <label class="font-semibold">Align:</label>
          <mat-radio-group [(ngModel)]="labelPosition">
            <mat-radio-button value="after" color="primary">After</mat-radio-button>
            <mat-radio-button value="before" color="primary">Before</mat-radio-button>
          </mat-radio-group>
        </div>

        <div>
          <mat-checkbox [(ngModel)]="checked" color="primary">Checked</mat-checkbox>
          <mat-checkbox [(ngModel)]="indeterminate" color="primary">Indeterminate</mat-checkbox>
          <mat-checkbox [(ngModel)]="disabled" color="primary">Disabled</mat-checkbox>
        </div>

        <div class="p-6 rounded-md bg-light mt-4">
          <h2 class="text-base font-semibold mb-4">Result</h2>
          <mat-checkbox [(ngModel)]="checked" color="primary" [(indeterminate)]="indeterminate"
            [labelPosition]="labelPosition" [disabled]="disabled">
            I'm a checkbox
          </mat-checkbox>
        </div>
`,dn=`  <div [formGroup]="toppings">
          <h4 class="text-sm font-semibold">Select your toppings:</h4>
          <p>
            <mat-checkbox formControlName="pepperoni" color="primary">Pepperoni</mat-checkbox>
          </p>
          <p>
            <mat-checkbox formControlName="extracheese" color="primary">Extra Cheese</mat-checkbox>
          </p>
          <p>
            <mat-checkbox formControlName="mushroom" color="primary">Mushroom</mat-checkbox>
          </p>
        </div>
        <div class="p-6 rounded-md bg-light mt-4" [formGroup]="toppings">
          <h2 class="text-base font-semibold mb-4">You chose:</h2>
          {{ toppings.value | json }}
        </div>
`;function Go(O,ge){if(O&1){let E=QM();ya(0,"div")(1,"mat-checkbox",31),mD("change",function(r){let v=kh(E).$index,a=rN();return Ph$1(a.update(r.checked,v))}),FN(2),nf()();}if(O&2){let E=ge.$implicit;sS(),aD("checked",E.completed),sS(),uf(" ",E.name," ");}}var pn=(()=>{class O{constructor(E){this._formBuilder=E,this.codeForBasicCheckbox=sn,this.codeForBasicCheckboxTs=nn,this.codeForConfigurableCheckbox=mn,this.codeForConfigurableCheckboxTs=on,this.codeForReactiveFormCheckbox=dn,this.codeForReactiveFormCheckboxTs=ln,this.toppings=this._formBuilder.group({pepperoni:false,extracheese:false,mushroom:false}),this.checked=false,this.indeterminate=false,this.labelPosition="after",this.disabled=false,this.task=Po$1({name:"Parent task",completed:false,subtasks:[{name:"Child task 1",completed:false},{name:"Child task 2",completed:false},{name:"Child task 3",completed:false}]}),this.partiallyComplete=rE(()=>{let U=this.task();return U.subtasks?U.subtasks.some(r=>r.completed)&&!U.subtasks.every(r=>r.completed):false});}update(E,U){this.task.update(r=>(U===void 0?(r.completed=E,r.subtasks?.forEach(v=>v.completed=E)):(r.subtasks[U].completed=E,r.completed=r.subtasks?.every(v=>v.completed)??true),z({},r)));}static{this.\u0275fac=function(U){return new(U||O)(W(Wl))};}static{this.\u0275cmp=$_({type:O,selectors:[["app-checkbox"]],decls:97,vars:26,consts:[[1,"cardWithShadow","theme-card","mb-0!"],[1,"p-6"],[1,"mb-0"],[1,"border-t","border-border","flex!","flex-col","gap-6"],[3,"isTitle"],["Ctitle",""],["output",""],[1,"example-section"],[1,"example-margin"],[1,"example-margin",3,"disabled"],[1,"example-list-section"],[1,"example-margin",3,"change","checked","indeterminate"],[1,"ms-6"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],[1,"font-semibold"],[3,"ngModelChange","ngModel"],["value","after","color","primary"],["value","before","color","primary"],["color","primary",3,"ngModelChange","ngModel"],[1,"p-6","rounded-md","bg-light","mt-4"],[1,"text-base","font-semibold","mb-4"],["color","primary",3,"ngModelChange","indeterminateChange","ngModel","indeterminate","labelPosition","disabled"],[3,"formGroup"],[1,"text-sm","font-semibold"],["formControlName","pepperoni","color","primary"],["formControlName","extracheese","color","primary"],["formControlName","mushroom","color","primary"],[1,"p-6","rounded-md","bg-light","mt-4",3,"formGroup"],[3,"change","checked"]],template:function(U,r){U&1&&(ya(0,"mat-card",0)(1,"div",1)(2,"mat-card-title",2),FN(3,"Checkbox"),nf()(),ya(4,"mat-card-content",3)(5,"app-code-view",4)(6,"h4",5),FN(7," Basic "),nf(),ya(8,"div",6)(9,"section",7)(10,"mat-checkbox",8),FN(11,"Check me!"),nf(),ya(12,"mat-checkbox",9),FN(13,"Disabled"),nf()(),ya(14,"section",7)(15,"span",10)(16,"mat-checkbox",11),mD("change",function(a){return r.update(a.checked)}),FN(17),nf()(),ya(18,"span",10)(19,"div",12),UM(20,Go,3,2,"div",null,HM),nf()()()(),ya(22,"div",13)(23,"pre"),FN(24,"          "),cD(25,"code",14),FN(26,`
        `),nf()(),ya(27,"div",15)(28,"pre"),FN(29,"          "),cD(30,"code",16),FN(31,`
        `),nf()()(),ya(32,"app-code-view",4)(33,"h4",5),FN(34," Configuration "),nf(),ya(35,"div",6)(36,"div")(37,"label",17),FN(38,"Align:"),nf(),ya(39,"mat-radio-group",18),GD("ngModelChange",function(a){return jN(r.labelPosition,a)||(r.labelPosition=a),a}),ya(40,"mat-radio-button",19),FN(41,"After"),nf(),ya(42,"mat-radio-button",20),FN(43,"Before"),nf()(),t_(),nf(),ya(44,"div")(45,"mat-checkbox",21),GD("ngModelChange",function(a){return jN(r.checked,a)||(r.checked=a),a}),FN(46,"Checked"),nf(),t_(),ya(47,"mat-checkbox",21),GD("ngModelChange",function(a){return jN(r.indeterminate,a)||(r.indeterminate=a),a}),FN(48,"Indeterminate"),nf(),t_(),ya(49,"mat-checkbox",21),GD("ngModelChange",function(a){return jN(r.disabled,a)||(r.disabled=a),a}),FN(50,"Disabled"),nf(),t_(),nf(),ya(51,"div",22)(52,"h2",23),FN(53,"Result"),nf(),ya(54,"mat-checkbox",24),GD("ngModelChange",function(a){return jN(r.checked,a)||(r.checked=a),a})("indeterminateChange",function(a){return jN(r.indeterminate,a)||(r.indeterminate=a),a}),FN(55," I'm a checkbox "),nf(),t_(),nf()(),ya(56,"div",13)(57,"pre"),FN(58,"          "),cD(59,"code",14),FN(60,`
        `),nf()(),ya(61,"div",15)(62,"pre"),FN(63,"          "),cD(64,"code",16),FN(65,`
        `),nf()()(),ya(66,"app-code-view",4)(67,"h4",5),FN(68," Reactive Form "),nf(),ya(69,"div",6)(70,"div",25)(71,"h4",26),FN(72,"Select your toppings:"),nf(),ya(73,"p")(74,"mat-checkbox",27),FN(75,"Pepperoni"),nf(),t_(),nf(),ya(76,"p")(77,"mat-checkbox",28),FN(78,"Extra Cheese"),nf(),t_(),nf(),ya(79,"p")(80,"mat-checkbox",29),FN(81,"Mushroom"),nf(),t_(),nf()(),ya(82,"div",30)(83,"h2",23),FN(84,"You chose:"),nf(),FN(85),sA(86,"json"),nf()(),ya(87,"div",13)(88,"pre"),FN(89,"          "),cD(90,"code",14),FN(91,`
        `),nf()(),ya(92,"div",15)(93,"pre"),FN(94,"          "),cD(95,"code",16),FN(96,`
        `),nf()()()()()),U&2&&(sS(5),aD("isTitle",true),sS(7),aD("disabled",true),sS(4),aD("checked",r.task().completed)("indeterminate",r.partiallyComplete()),sS(),uf(" ",r.task().name," "),sS(3),$M(r.task().subtasks),sS(5),aD("highlight",r.codeForBasicCheckbox),sS(5),aD("highlightAuto",r.codeForBasicCheckboxTs),sS(2),aD("isTitle",true),sS(7),$D("ngModel",r.labelPosition),r_(),sS(6),$D("ngModel",r.checked),r_(),sS(2),$D("ngModel",r.indeterminate),r_(),sS(2),$D("ngModel",r.disabled),r_(),sS(5),$D("ngModel",r.checked)("indeterminate",r.indeterminate),aD("labelPosition",r.labelPosition)("disabled",r.disabled),r_(),sS(5),aD("highlight",r.codeForConfigurableCheckbox),sS(5),aD("highlightAuto",r.codeForConfigurableCheckboxTs),sS(2),aD("isTitle",true),sS(4),aD("formGroup",r.toppings),sS(4),r_(),sS(3),r_(),sS(3),r_(),sS(2),aD("formGroup",r.toppings),sS(3),uf(" ",cA(86,24,r.toppings.value)," "),sS(5),aD("highlight",r.codeForReactiveFormCheckbox),sS(5),aD("highlightAuto",r.codeForReactiveFormCheckboxTs));},dependencies:[Eg,nn$1,Mo$1,ja$1,Eb,Db,Mb,Vh,Dh,Sh,Al,Ph,Ut,Ll,MI,oe,he,le,_,Ix],encapsulation:2});}}return O})();var un=`  import {Component} from '@angular/core';
    import {MatRadioModule} from '@angular/material/radio';

    /**
     * @title Basic radios
     */
    @Component({
        selector: 'app-radio',
        imports: [MatRadioModule],
        templateUrl: './radio.component.html'
    })
    export class AppRadioComponent {
        constructor() {}
    }
`,fn=`  import {Component} from '@angular/core';
    import {FormsModule} from '@angular/forms';
    import {MatRadioModule} from '@angular/material/radio';

    /**
     * @title Radios with ngModel
     */
    @Component({
        selector: 'app-radio',
        imports: [MatRadioModule, FormsModule],
        templateUrl: './radio.component.html'
    })
    export class AppRadioComponent {
        constructor() {}

        favoriteSeason: string;
        seasons: string[] = ['Winter', 'Spring', 'Summer', 'Autumn'];
    }
`;var vn=`  <mat-radio-group aria-label="Select an option">
          <mat-radio-button value="1" color="primary">Option 1</mat-radio-button>
          <mat-radio-button value="2" color="primary">Option 2</mat-radio-button>
        </mat-radio-group>
`,hn=`  <label id="example-radio-group-label" class="font-semibold block text-sm">Pick your favorite season</label>
        <mat-radio-group aria-labelledby="example-radio-group-label" class="example-radio-group"
          [(ngModel)]="favoriteSeason">
          @for(season of seasons; track season) {
          <mat-radio-button class="example-radio-button" color="primary" [value]="season">
            {{ season }}
          </mat-radio-button>
          }
        </mat-radio-group>
        <div class="p-6 rounded-md bg-light mt-4">
          <div class="font-semibold text-sm">
            Your favorite season is: {{ favoriteSeason }}
          </div>
        </div>
`;function jo(O,ge){if(O&1&&(ya(0,"mat-radio-button",16),FN(1),nf()),O&2){let E=ge.$implicit;aD("value",E),sS(),uf(" ",E," ");}}var gn=(()=>{class O{constructor(){this.codeForBasicRadio=vn,this.codeForBasicRadioTs=un,this.codeForngModelRadio=hn,this.codeForngModelRadioTs=fn,this.seasons=["Winter","Spring","Summer","Autumn"];}static{this.\u0275fac=function(U){return new(U||O)};}static{this.\u0275cmp=$_({type:O,selectors:[["app-radio"]],decls:46,vars:8,consts:[[1,"cardWithShadow","theme-card","mb-0!"],[1,"p-6"],[1,"mb-0"],[1,"border-t","border-border","flex!","flex-col","gap-6"],[3,"isTitle"],["Ctitle",""],["output",""],["aria-label","Select an option"],["value","1","color","primary"],["value","2","color","primary"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["id","example-radio-group-label",1,"font-semibold","block","text-sm"],["aria-labelledby","example-radio-group-label",1,"example-radio-group",3,"ngModelChange","ngModel"],["color","primary",1,"example-radio-button",3,"value"],[1,"p-6","rounded-md","bg-light","mt-4"],[1,"font-semibold","text-sm"]],template:function(U,r){U&1&&(ya(0,"mat-card",0)(1,"div",1)(2,"mat-card-title",2),FN(3,"Radio"),nf()(),ya(4,"mat-card-content",3)(5,"app-code-view",4)(6,"h4",5),FN(7," Basic "),nf(),ya(8,"div",6)(9,"mat-radio-group",7)(10,"mat-radio-button",8),FN(11,"Option 1"),nf(),ya(12,"mat-radio-button",9),FN(13,"Option 2"),nf()()(),ya(14,"div",10)(15,"pre"),FN(16,"          "),cD(17,"code",11),FN(18,`
        `),nf()(),ya(19,"div",12)(20,"pre"),FN(21,"          "),cD(22,"code",13),FN(23,`
        `),nf()()(),ya(24,"app-code-view",4)(25,"h4",5),FN(26," ngModel "),nf(),ya(27,"div",6)(28,"label",14),FN(29,"Pick your favorite season"),nf(),ya(30,"mat-radio-group",15),GD("ngModelChange",function(a){return jN(r.favoriteSeason,a)||(r.favoriteSeason=a),a}),UM(31,jo,2,2,"mat-radio-button",16,HM),nf(),t_(),ya(33,"div",17)(34,"div",18),FN(35),nf()()(),ya(36,"div",10)(37,"pre"),FN(38,"          "),cD(39,"code",11),FN(40,`
        `),nf()(),ya(41,"div",12)(42,"pre"),FN(43,"          "),cD(44,"code",13),FN(45,`
        `),nf()()()()()),U&2&&(sS(5),aD("isTitle",true),sS(12),aD("highlight",r.codeForBasicRadio),sS(5),aD("highlightAuto",r.codeForBasicRadioTs),sS(2),aD("isTitle",true),sS(6),$D("ngModel",r.favoriteSeason),r_(),sS(),$M(r.seasons),sS(4),uf(" Your favorite season is: ",r.favoriteSeason," "),sS(4),aD("highlight",r.codeForngModelRadio),sS(5),aD("highlightAuto",r.codeForngModelRadioTs));},dependencies:[Eg,Mo$1,ja$1,Eb,Db,Mb,Vh,Dh,Al,Ph,oe,he,le,_],encapsulation:2});}}return O})();var Ei=`  import {ChangeDetectionStrategy, Component} from '@angular/core';
    import {MatDatepickerModule} from '@angular/material/datepicker';
    import {MatInputModule} from '@angular/material/input';
    import {MatFormFieldModule} from '@angular/material/form-field';
    import {provideNativeDateAdapter} from '@angular/material/core';

    /**
     * @title Basic datepicker */
     */
    @Component({
        selector: 'app-datepicker',
        imports: [MatFormFieldModule, MatInputModule, MatDatepickerModule],
        templateUrl: './datepicker.component.html',
        styleUrls: ['datepicker.component.scss'],
    })
    export class AppDatepickerComponent {
        constructor() {}
    }
`,bn=`  import {ChangeDetectionStrategy, Component, Injectable, inject} from '@angular/core';
    import {DateAdapter, provideNativeDateAdapter} from '@angular/material/core';
    import {
    DateRange,
    MAT_DATE_RANGE_SELECTION_STRATEGY,
    MatDateRangeSelectionStrategy,
    MatDatepickerModule,
    } from '@angular/material/datepicker';
    import {MatFormFieldModule} from '@angular/material/form-field';

    @Injectable()
    export class FiveDayRangeSelectionStrategy<D>
      implements MatDateRangeSelectionStrategy<D> {
      constructor(private _dateAdapter: DateAdapter<D>) { }
    
      selectionFinished(date: D | null): DateRange<D> {
        return this._createFiveDayRange(date);
      }
    
      createPreview(activeDate: D | null): DateRange<D> {
        return this._createFiveDayRange(activeDate);
      }
    
      private _createFiveDayRange(date: D | null): DateRange<D> {
        if (date) {
          const start = this._dateAdapter.addCalendarDays(date, -2);
          const end = this._dateAdapter.addCalendarDays(date, 2);
          return new DateRange<D>(start, end);
        }
    
        return new DateRange<D>(null, null);
      }
    }

    /**
     * @title Date range picker with a custom selection strategy */
     */
    @Component({
        selector: 'app-datepicker',
        imports: [MatFormFieldModule, MatInputModule, MatDatepickerModule],
        templateUrl: './datepicker.component.html',
        styleUrls: ['datepicker.component.scss'],
        providers: [
            {
            provide: MAT_DATE_RANGE_SELECTION_STRATEGY,
            useClass: FiveDayRangeSelectionStrategy,
            },
            provideNativeDateAdapter(),
        ],
        imports: [MatFormFieldModule, MatDatepickerModule],
            changeDetection: ChangeDetectionStrategy.OnPush,
        })
    export class AppDatepickerComponent {
        constructor() {}
    }
`,xn=`  import {ChangeDetectionStrategy, Component} from '@angular/core';
    import {JsonPipe} from '@angular/common';
    import {ChangeDetectionStrategy, Component} from '@angular/core';
    import {FormControl, FormGroup, FormsModule, ReactiveFormsModule} from '@angular/forms';
    import {provideNativeDateAdapter} from '@angular/material/core';
    import {MatDatepickerModule} from '@angular/material/datepicker';
    import {MatFormFieldModule} from '@angular/material/form-field';

    /**
     * @title Date range picker forms integration */
     */
    @Component({
        selector: 'app-datepicker',
        imports: [MatFormFieldModule, MatDatepickerModule, FormsModule, ReactiveFormsModule, JsonPipe],
        templateUrl: './datepicker.component.html',
        styleUrls: ['datepicker.component.scss'],
    })
    export class AppDatepickerComponent {
        constructor() {}

        range = new FormGroup({
            start: new FormControl<Date | null>(null),
            end: new FormControl<Date | null>(null),
        });
    }
`,Pa=`  import {ChangeDetectionStrategy, Component} from '@angular/core';
    import {MatButtonModule} from '@angular/material/button';
    import {MatDatepickerModule} from '@angular/material/datepicker';
    import {MatInputModule} from '@angular/material/input';
    import {MatIconModule} from '@angular/material/icon';
    import {MatFormFieldModule} from '@angular/material/form-field';
    import {provideNativeDateAdapter} from '@angular/material/core';

    /**
     * @title Datepicker action buttons */
     */
    @Component({
        selector: 'app-datepicker',
        imports: [MatFormFieldModule, MatInputModule, MatDatepickerModule, MatButtonModule, MatIconModule],
        changeDetection: ChangeDetectionStrategy.OnPush,
        providers: [provideNativeDateAdapter()],
        templateUrl: './datepicker.component.html',
        styleUrls: ['datepicker.component.scss'],
    })
    export class AppDatepickerComponent {
        constructor() {}
    }
`,yn=`  import {ChangeDetectionStrategy, Component} from '@angular/core';
    import {FormControl, FormGroup, FormsModule, ReactiveFormsModule} from '@angular/forms';
    import {provideNativeDateAdapter} from '@angular/material/core';
    import {MatDatepickerModule} from '@angular/material/datepicker';
    import {MatFormFieldModule} from '@angular/material/form-field';

    const today = new Date();
    const month = today.getMonth();
    const year = today.getFullYear();

    /**
     * @title Datepicker action buttons */
     */
    @Component({
        selector: 'app-datepicker',
        providers: [provideNativeDateAdapter()],
        imports: [MatFormFieldModule, MatDatepickerModule, FormsModule, ReactiveFormsModule],
        changeDetection: ChangeDetectionStrategy.OnPush,
        templateUrl: './datepicker.component.html',
        styleUrls: ['datepicker.component.scss'],
    })
    export class AppDatepickerComponent {
        constructor() {}

        campaignOne = new FormGroup({
            start: new FormControl(new Date(year, month, 13)),
            end: new FormControl(new Date(year, month, 16)),
          });
          campaignTwo = new FormGroup({
            start: new FormControl(new Date(year, month, 15)),
            end: new FormControl(new Date(year, month, 19)),
        });
    }
`,Sn=`  import {ChangeDetectionStrategy, Component, ViewEncapsulation} from '@angular/core';
    import {provideNativeDateAdapter} from '@angular/material/core';
    import {MatCalendarCellClassFunction, MatDatepickerModule} from '@angular/material/datepicker';
    import {MatFormFieldModule} from '@angular/material/form-field';
    import {MatInputModule} from '@angular/material/input';

    /**
     * @title Datepicker with custom date classes */
     */
    @Component({
        selector: 'app-datepicker',
        encapsulation: ViewEncapsulation.None,
        providers: [provideNativeDateAdapter()],
        imports: [MatFormFieldModule, MatInputModule, MatDatepickerModule],
        changeDetection: ChangeDetectionStrategy.OnPush,
        templateUrl: './datepicker.component.html',
        styleUrls: ['datepicker.component.scss'],
    })
    export class AppDatepickerComponent {
        constructor() {}

        dateClass: MatCalendarCellClassFunction<Date> = (cellDate, view) => {
            // Only highligh dates inside the month view.
            if (view === 'month') {
              const date = cellDate.getDate();
        
              // Highlight the 1st and 20th day of each month.
              return date === 1 || date === 20 ? 'example-custom-date-class' : '';
            }
        
            return '';
        };
    }
`,En=`  import {ChangeDetectionStrategy, Component, signal} from '@angular/core';
    import {provideNativeDateAdapter} from '@angular/material/core';
    import {MatDatepickerInputEvent, MatDatepickerModule} from '@angular/material/datepicker';
    import {MatFormFieldModule} from '@angular/material/form-field';
    import {MatInputModule} from '@angular/material/input';

    /**
     * @title Datepicker input and change events */
     */
    @Component({
        selector: 'app-datepicker',
        providers: [provideNativeDateAdapter()],
        imports: [MatFormFieldModule, MatInputModule, MatDatepickerModule],
        changeDetection: ChangeDetectionStrategy.OnPush,
        templateUrl: './datepicker.component.html',
        styleUrls: ['datepicker.component.scss'],
    })
    export class AppDatepickerComponent {
        constructor() {}

        events: string[] = [];
        
          addEvent(type: string, event: MatDatepickerInputEvent<Date>) {
            this.events.push('{type}: {event.value}');
        }
    }
`,Tn=`  import {ChangeDetectionStrategy, Component, model} from '@angular/core';
    import {MatCardModule} from '@angular/material/card';
    import {provideNativeDateAdapter} from '@angular/material/core';
    import {MatDatepickerModule} from '@angular/material/datepicker';

    /**
     * @title Datepicker inline calendar example */
     */
    @Component({
        selector: 'app-datepicker',
        providers: [provideNativeDateAdapter()],
        imports: [MatCardModule, MatDatepickerModule],
        changeDetection: ChangeDetectionStrategy.OnPush,
        templateUrl: './datepicker.component.html',
        styleUrls: ['datepicker.component.scss'],
    })
    export class AppDatepickerComponent {
        constructor() {}

        selected: Date | null;
    }
`,Cn=`  import {ChangeDetectionStrategy, Component} from '@angular/core';
    import {provideNativeDateAdapter} from '@angular/material/core';
    import {MatDatepickerModule} from '@angular/material/datepicker';
    import {MatFormFieldModule} from '@angular/material/form-field';
    import {MatInputModule} from '@angular/material/input';

    /**
     * @title Datepicker start date */
     */
    @Component({
        selector: 'app-datepicker',
        providers: [provideNativeDateAdapter()],
        imports: [MatFormFieldModule, MatInputModule, MatDatepickerModule],
        changeDetection: ChangeDetectionStrategy.OnPush,
        templateUrl: './datepicker.component.html',
        styleUrls: ['datepicker.component.scss'],
    })
    export class AppDatepickerComponent {
        constructor() {}

        startDate = new Date(1990, 0, 1);
    }
`;var In=`  <mat-form-field appearance="outline" class="w-full">
              <mat-label>Choose a date</mat-label>
              <input matInput [matDatepicker]="picker" />
              <mat-hint>MM/DD/YYYY</mat-hint>
              <mat-datepicker-toggle matIconSuffix [for]="picker"></mat-datepicker-toggle>
              <mat-datepicker #picker></mat-datepicker>
            </mat-form-field>
`,Mn=`  <mat-form-field appearance="outline" class="w-full">
              <mat-label>Enter a date range</mat-label>
              <mat-date-range-input [rangePicker]="custompicker">
                <input matStartDate placeholder="Start date" />
                <input matEndDate placeholder="End date" />
              </mat-date-range-input>
              <mat-hint>MM/DD/YYYY \u2013 MM/DD/YYYY</mat-hint>
              <mat-datepicker-toggle matIconSuffix [for]="custompicker"></mat-datepicker-toggle>
              <mat-date-range-picker #custompicker></mat-date-range-picker>
            </mat-form-field>
`,wn=`  <mat-form-field appearance="outline" class="w-full">
              <mat-label>Enter a date range</mat-label>
              <mat-date-range-input [formGroup]="range" [rangePicker]="formpicker">
                <input matStartDate formControlName="start" placeholder="Start date" />
                <input matEndDate formControlName="end" placeholder="End date" />
              </mat-date-range-input>
              <mat-hint>MM/DD/YYYY \u2013 MM/DD/YYYY</mat-hint>
              <mat-datepicker-toggle matIconSuffix [for]="formpicker"></mat-datepicker-toggle>
              <mat-date-range-picker #formpicker></mat-date-range-picker>
              @if(range.controls.start.hasError('matStartDateInvalid')) {
              <mat-error>Invalid start date</mat-error>
              } @if(range.controls.end.hasError('matEndDateInvalid')) {
              <mat-error>Invalid end date</mat-error>
              }
            </mat-form-field>
            <div class="p-6 rounded-md bg-light mt-4">
              <p class="text-sm font-semibold">
                Selected range: {{ range.value | json }}
              </p>
            </div>
`,kn=`  <mat-form-field appearance="outline" class="w-full">
              <mat-label>Choose a date</mat-label>
              <input matInput [matDatepicker]="datepicker" />
              <mat-hint>MM/DD/YYYY</mat-hint>
              <mat-datepicker-toggle matIconSuffix [for]="datepicker"></mat-datepicker-toggle>
              <mat-datepicker #datepicker>
                <mat-datepicker-actions>
                  <button mat-button matDatepickerCancel>Cancel</button>
                  <button mat-raised-button color="primary" matDatepickerApply>
                    Apply
                  </button>
                </mat-datepicker-actions>
              </mat-datepicker>
            </mat-form-field>

            <mat-form-field appearance="outline" class="w-full">
              <mat-label>Enter a date range</mat-label>
              <mat-date-range-input [rangePicker]="rangePicker">
                <input matStartDate placeholder="Start date" />
                <input matEndDate placeholder="End date" />
              </mat-date-range-input>
              <mat-hint>MM/DD/YYYY \u2013 MM/DD/YYYY</mat-hint>
              <mat-datepicker-toggle matIconSuffix [for]="rangePicker"></mat-datepicker-toggle>
              <mat-date-range-picker #rangePicker>
                <mat-date-range-picker-actions>
                  <button mat-button matDateRangePickerCancel>Cancel</button>
                  <button mat-raised-button color="primary" matDateRangePickerApply>
                    Apply
                  </button>
                </mat-date-range-picker-actions>
              </mat-date-range-picker>
            </mat-form-field>
`,Fn=`  <mat-form-field class="w-full" appearance="outline">
              <mat-label>First campaign</mat-label>
              <mat-date-range-input [formGroup]="campaignOne" [rangePicker]="campaignOnePicker"
                [comparisonStart]="campaignTwo.value.start" [comparisonEnd]="campaignTwo.value.end">
                <input matStartDate placeholder="Start date" formControlName="start" />
                <input matEndDate placeholder="End date" formControlName="end" />
              </mat-date-range-input>
              <mat-hint>MM/DD/YYYY \u2013 MM/DD/YYYY</mat-hint>
              <mat-datepicker-toggle matIconSuffix [for]="campaignOnePicker"></mat-datepicker-toggle>
              <mat-date-range-picker #campaignOnePicker></mat-date-range-picker>
            </mat-form-field>

            <mat-form-field class="w-full mt-5" appearance="outline">
              <mat-label>Second campaign</mat-label>
              <mat-date-range-input [formGroup]="campaignTwo" [rangePicker]="campaignTwoPicker"
                [comparisonStart]="campaignOne.value.start" [comparisonEnd]="campaignOne.value.end">
                <input matStartDate placeholder="Start date" formControlName="start" />
                <input matEndDate placeholder="End date" formControlName="end" />
              </mat-date-range-input>
              <mat-datepicker-toggle matIconSuffix [for]="campaignTwoPicker"></mat-datepicker-toggle>
              <mat-hint>MM/DD/YYYY \u2013 MM/DD/YYYY</mat-hint>
              <mat-date-range-picker #campaignTwoPicker></mat-date-range-picker>
            </mat-form-field>
`,An=`  <mat-form-field class="w-full" appearance="outline">
              <mat-label>Choose a date</mat-label>
              <input matInput [matDatepicker]="openpicker" />
              <mat-hint>MM/DD/YYYY</mat-hint>
              <mat-datepicker #openpicker></mat-datepicker>
            </mat-form-field>
            <button mat-flat-button color="primary" (click)="openpicker.open()">
              Open
            </button>
`,Dn=`  <mat-form-field class="w-full" appearance="outline">
              <mat-label>Choose a date</mat-label>
              <input matInput [matDatepicker]="iconpicker" />
              <mat-hint>MM/DD/YYYY</mat-hint>
              <mat-datepicker-toggle matIconSuffix [for]="iconpicker">
                <mat-icon matDatepickerToggleIcon>keyboard_arrow_down</mat-icon>
              </mat-datepicker-toggle>
              <mat-datepicker #iconpicker></mat-datepicker>
            </mat-form-field>
`,Pn=`  <mat-form-field class="w-full" appearance="outline">
              <mat-label>Choose a date</mat-label>
              <input matInput [matDatepicker]="customdatepicker" />
              <mat-hint>MM/DD/YYYY</mat-hint>
              <mat-datepicker-toggle matIconSuffix [for]="customdatepicker"></mat-datepicker-toggle>
              <mat-datepicker [dateClass]="dateClass" #customdatepicker></mat-datepicker>
            </mat-form-field>
`,Rn=`  <mat-form-field color="accent" appearance="outline" class="w-full">
              <mat-label>Inherited calendar color</mat-label>
              <input matInput [matDatepicker]="picker1" />
              <mat-hint>MM/DD/YYYY</mat-hint>
              <mat-datepicker-toggle matIconSuffix [for]="picker1"></mat-datepicker-toggle>
              <mat-datepicker #picker1></mat-datepicker>
            </mat-form-field>

            <mat-form-field color="accent" appearance="outline" class="w-full mt-5">
              <mat-label>Custom calendar color</mat-label>
              <input matInput [matDatepicker]="picker2" />
              <mat-hint>MM/DD/YYYY</mat-hint>
              <mat-datepicker-toggle matIconSuffix [for]="picker2"></mat-datepicker-toggle>
              <mat-datepicker #picker2 color="primary"></mat-datepicker>
            </mat-form-field>
`,On=`  <mat-form-field class="w-full" appearance="outline">
              <mat-label>Input & change events</mat-label>
              <input matInput [matDatepicker]="eventpicker" (dateInput)="addEvent('input', $event)"
                (dateChange)="addEvent('change', $event)" />
              <mat-hint>MM/DD/YYYY</mat-hint>
              <mat-datepicker-toggle matIconSuffix [for]="eventpicker"></mat-datepicker-toggle>
              <mat-datepicker #eventpicker></mat-datepicker>
            </mat-form-field>

            <div class="bg-light rounded-md p-6 mt-4">
              <h2 class="text-base font-semibold mb-4">Logs:</h2>
              @for(e of events; track e) {
              <div>{{ e }}</div>
              }
            </div>
`,Nn=`  <p>
              <mat-form-field class="w-full" appearance="outline">
                <mat-label>Completely disabled</mat-label>
                <input matInput [matDatepicker]="dp1" disabled />
                <mat-hint>MM/DD/YYYY</mat-hint>
                <mat-datepicker-toggle matIconSuffix [for]="dp1"></mat-datepicker-toggle>
                <mat-datepicker #dp1></mat-datepicker>
              </mat-form-field>
            </p>

            <p>
              <mat-form-field class="w-full" appearance="outline">
                <mat-label>Popup disabled</mat-label>
                <input matInput [matDatepicker]="dp2" />
                <mat-hint>MM/DD/YYYY</mat-hint>
                <mat-datepicker-toggle matIconSuffix [for]="dp2" disabled></mat-datepicker-toggle>
                <mat-datepicker #dp2></mat-datepicker>
              </mat-form-field>
            </p>

            <p>
              <mat-form-field class="w-full" appearance="outline">
                <mat-label>Input disabled</mat-label>
                <input matInput [matDatepicker]="dp3" disabled />
                <mat-hint>MM/DD/YYYY</mat-hint>
                <mat-datepicker-toggle matIconSuffix [for]="dp3"></mat-datepicker-toggle>
                <mat-datepicker #dp3 disabled="false"></mat-datepicker>
              </mat-form-field>
            </p>
`,Ln=`  <mat-card class="demo-inline-calendar-card cardWithShadow">
              <mat-calendar [(selected)]="selected"></mat-calendar>
            </mat-card>
            <p class="text-sm font-semibold mt-4">
              Selected date: {{ selected }}
            </p>
`,_n=`  <mat-form-field appearance="outline" class="w-full">
              <mat-label>Choose a date</mat-label>
              <input matInput [matDatepicker]="startpicker" />
              <mat-hint>MM/DD/YYYY</mat-hint>
              <mat-datepicker-toggle matIconSuffix [for]="startpicker"></mat-datepicker-toggle>
              <mat-datepicker #startpicker startView="year" [startAt]="startDate"></mat-datepicker>
            </mat-form-field>
`,zn=`  <mat-form-field class="w-full" appearance="outline">
              <mat-label>Choose a date</mat-label>
              <input matInput [matDatepicker]="touchpicker" />
              <mat-hint>MM/DD/YYYY</mat-hint>
              <mat-datepicker-toggle matIconSuffix [for]="touchpicker"></mat-datepicker-toggle>
              <mat-datepicker touchUi #touchpicker></mat-datepicker>
            </mat-form-field>
`;function Vo(O,ge){O&1&&(ya(0,"mat-error"),FN(1,"Invalid start date"),nf());}function Wo(O,ge){O&1&&(ya(0,"mat-error"),FN(1,"Invalid end date"),nf());}function Zo(O,ge){if(O&1&&(ya(0,"div"),FN(1),nf()),O&2){let E=ge.$implicit;sS(),VD(E);}}var Un=new Date,si=Un.getMonth(),mi=Un.getFullYear(),Ko=(()=>{class O{constructor(E){this._dateAdapter=E;}selectionFinished(E){return this._createFiveDayRange(E)}createPreview(E){return this._createFiveDayRange(E)}_createFiveDayRange(E){if(E){let U=this._dateAdapter.addCalendarDays(E,-2),r=this._dateAdapter.addCalendarDays(E,2);return new me(U,r)}return new me(null,null)}static{this.\u0275fac=function(U){return new(U||O)(M(ie))};}static{this.\u0275prov=x({token:O,factory:O.\u0275fac});}}return O})(),Bn=(()=>{class O{addEvent(E,U){this.events.push(`${E}: ${U.value}`);}constructor(){this.codeForBasicDatepicker=In,this.codeForBasicDatepickerTs=Ei,this.codeForCustomSelectionDatepicker=Mn,this.codeForCustomSelectionDatepickerTs=bn,this.codeForFormsIntegrationDatepicker=wn,this.codeForFormsIntegrationDatepickerTs=xn,this.codeForActionButtonsDatepicker=kn,this.codeForActionButtonsDatepickerTs=Pa,this.codeForDateRangePickerDatepicker=Fn,this.codeForDateRangePickerDatepickerTs=yn,this.codeForOpenMethodDatepicker=An,this.codeForOpenMethodDatepickerTs=Pa,this.codeForCustomIconDatepicker=Dn,this.codeForCustomIconDatepickerTs=Pa,this.codeForCustomDateClassesDatepicker=Pn,this.codeForCustomDateClassesDatepickerTs=Sn,this.codeForPalleteColorsDatepicker=Rn,this.codeForPalleteColorsDatepickerTs=Pa,this.codeForChangeEventsDatepicker=On,this.codeForChangeEventsDatepickerTs=En,this.codeForDisabledDatepicker=Nn,this.codeForDisabledDatepickerTs=Ei,this.codeForInlineDatepicker=Ln,this.codeForInlineDatepickerTs=Tn,this.codeForStartDateDatepicker=_n,this.codeForStartDateDatepickerTs=Cn,this.codeForTouchUIDatepicker=zn,this.codeForTouchUIDatepickerTs=Pa,this.startDate=new Date(1990,0,1),this.campaignOne=new Xe({start:new ht(new Date(mi,si,13)),end:new ht(new Date(mi,si,16))}),this.campaignTwo=new Xe({start:new ht(new Date(mi,si,15)),end:new ht(new Date(mi,si,19))}),this.range=new Xe({start:new ht(null),end:new ht(null)}),this.dateClass=(E,U)=>{if(U==="month"){let r=E.getDate();return r===1||r===20?"example-custom-date-class":""}return ""},this.events=[];}static{this.\u0275fac=function(U){return new(U||O)};}static{this.\u0275cmp=$_({type:O,selectors:[["app-datepicker"]],features:[qN([Sl(),{provide:wi$1,useClass:Ko}])],decls:419,vars:93,consts:[["picker",""],["custompicker",""],["formpicker",""],["datepicker",""],["rangePicker",""],["campaignOnePicker",""],["campaignTwoPicker",""],["openpicker",""],["iconpicker",""],["customdatepicker",""],["picker1",""],["picker2",""],["eventpicker",""],["dp1",""],["dp2",""],["dp3",""],["startpicker",""],["touchpicker",""],[1,"cardWithShadow","theme-card","mb-0!"],[1,"p-6"],[1,"mb-0"],[1,"border-t","border-border"],[1,"grid","grid-cols-12","gap-6"],[1,"col-span-12","lg:col-span-6"],[3,"isTitle"],["Ctitle",""],["output",""],["appearance","outline",1,"w-full"],["matInput","",3,"matDatepicker"],["matIconSuffix","",3,"for"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],[3,"rangePicker"],["matStartDate","","placeholder","Start date"],["matEndDate","","placeholder","End date"],[3,"formGroup","rangePicker"],["matStartDate","","formControlName","start","placeholder","Start date"],["matEndDate","","formControlName","end","placeholder","End date"],[1,"p-6","rounded-md","bg-light","mt-4"],[1,"text-sm","font-semibold"],["mat-button","","matDatepickerCancel",""],["mat-raised-button","","color","primary","matDatepickerApply",""],["mat-button","","matDateRangePickerCancel",""],["mat-raised-button","","color","primary","matDateRangePickerApply",""],[3,"formGroup","rangePicker","comparisonStart","comparisonEnd"],["matStartDate","","placeholder","Start date","formControlName","start"],["matEndDate","","placeholder","End date","formControlName","end"],["appearance","outline",1,"w-full","mt-5"],["mat-flat-button","","color","primary",3,"click"],["matDatepickerToggleIcon",""],[3,"dateClass"],["color","accent","appearance","outline",1,"w-full"],["color","accent","appearance","outline",1,"w-full","mt-5"],["color","primary"],["matInput","",3,"dateInput","dateChange","matDatepicker"],[1,"bg-light","rounded-md","p-6","mt-4"],[1,"text-base","font-semibold","mb-4"],["matInput","","disabled","",3,"matDatepicker"],["matIconSuffix","","disabled","",3,"for"],["disabled","false"],[1,"demo-inline-calendar-card","cardWithShadow"],[3,"selectedChange","selected"],[1,"text-sm","font-semibold","mt-4"],["startView","year",3,"startAt"],["touchUi",""]],template:function(U,r){if(U&1){let v=QM();ya(0,"mat-card",18)(1,"div",19)(2,"mat-card-title",20),FN(3,"Datepicker"),nf()(),ya(4,"mat-card-content",21)(5,"div",22)(6,"div",23)(7,"app-code-view",24)(8,"h4",25),FN(9," Basic "),nf(),ya(10,"div",26)(11,"mat-form-field",27)(12,"mat-label"),FN(13,"Choose a date"),nf(),cD(14,"input",28),ya(15,"mat-hint"),FN(16,"MM/DD/YYYY"),nf(),cD(17,"mat-datepicker-toggle",29)(18,"mat-datepicker",null,0),nf()(),ya(20,"div",30)(21,"pre"),FN(22,"              "),cD(23,"code",31),FN(24,`
            `),nf()(),ya(25,"div",32)(26,"pre"),FN(27,"              "),cD(28,"code",33),FN(29,`
            `),nf()()()(),ya(30,"div",23)(31,"app-code-view",24)(32,"h4",25),FN(33," Custom Selection "),nf(),ya(34,"div",26)(35,"mat-form-field",27)(36,"mat-label"),FN(37,"Enter a date range"),nf(),ya(38,"mat-date-range-input",34),cD(39,"input",35)(40,"input",36),nf(),ya(41,"mat-hint"),FN(42,"MM/DD/YYYY \u2013 MM/DD/YYYY"),nf(),cD(43,"mat-datepicker-toggle",29)(44,"mat-date-range-picker",null,1),nf()(),ya(46,"div",30)(47,"pre"),FN(48,"              "),cD(49,"code",31),FN(50,`
            `),nf()(),ya(51,"div",32)(52,"pre"),FN(53,"              "),cD(54,"code",33),FN(55,`
            `),nf()()()(),ya(56,"div",23)(57,"app-code-view",24)(58,"h4",25),FN(59," Forms integration "),nf(),ya(60,"div",26)(61,"mat-form-field",27)(62,"mat-label"),FN(63,"Enter a date range"),nf(),ya(64,"mat-date-range-input",37),cD(65,"input",38),t_(),cD(66,"input",39),t_(),nf(),ya(67,"mat-hint"),FN(68,"MM/DD/YYYY \u2013 MM/DD/YYYY"),nf(),cD(69,"mat-datepicker-toggle",29)(70,"mat-date-range-picker",null,2),jM(72,Vo,2,0,"mat-error"),jM(73,Wo,2,0,"mat-error"),nf(),ya(74,"div",40)(75,"p",41),FN(76),sA(77,"json"),nf()()(),ya(78,"div",30)(79,"pre"),FN(80,"              "),cD(81,"code",31),FN(82,`
            `),nf()(),ya(83,"div",32)(84,"pre"),FN(85,"              "),cD(86,"code",33),FN(87,`
            `),nf()()()(),ya(88,"div",23)(89,"app-code-view",24)(90,"h4",25),FN(91," Action buttons "),nf(),ya(92,"div",26)(93,"mat-form-field",27)(94,"mat-label"),FN(95,"Choose a date"),nf(),cD(96,"input",28),ya(97,"mat-hint"),FN(98,"MM/DD/YYYY"),nf(),cD(99,"mat-datepicker-toggle",29),ya(100,"mat-datepicker",null,3)(102,"mat-datepicker-actions")(103,"button",42),FN(104,"Cancel"),nf(),ya(105,"button",43),FN(106," Apply "),nf()()()(),ya(107,"mat-form-field",27)(108,"mat-label"),FN(109,"Enter a date range"),nf(),ya(110,"mat-date-range-input",34),cD(111,"input",35)(112,"input",36),nf(),ya(113,"mat-hint"),FN(114,"MM/DD/YYYY \u2013 MM/DD/YYYY"),nf(),cD(115,"mat-datepicker-toggle",29),ya(116,"mat-date-range-picker",null,4)(118,"mat-date-range-picker-actions")(119,"button",44),FN(120,"Cancel"),nf(),ya(121,"button",45),FN(122," Apply "),nf()()()()(),ya(123,"div",30)(124,"pre"),FN(125,"              "),cD(126,"code",31),FN(127,`
            `),nf()(),ya(128,"div",32)(129,"pre"),FN(130,"              "),cD(131,"code",33),FN(132,`
            `),nf()()()(),ya(133,"div",23)(134,"app-code-view",24)(135,"h4",25),FN(136," Date range picker "),nf(),ya(137,"div",26)(138,"mat-form-field",27)(139,"mat-label"),FN(140,"First campaign"),nf(),ya(141,"mat-date-range-input",46),cD(142,"input",47),t_(),cD(143,"input",48),t_(),nf(),ya(144,"mat-hint"),FN(145,"MM/DD/YYYY \u2013 MM/DD/YYYY"),nf(),cD(146,"mat-datepicker-toggle",29)(147,"mat-date-range-picker",null,5),nf(),ya(149,"mat-form-field",49)(150,"mat-label"),FN(151,"Second campaign"),nf(),ya(152,"mat-date-range-input",46),cD(153,"input",47),t_(),cD(154,"input",48),t_(),nf(),cD(155,"mat-datepicker-toggle",29),ya(156,"mat-hint"),FN(157,"MM/DD/YYYY \u2013 MM/DD/YYYY"),nf(),cD(158,"mat-date-range-picker",null,6),nf()(),ya(160,"div",30)(161,"pre"),FN(162,"              "),cD(163,"code",31),FN(164,`
            `),nf()(),ya(165,"div",32)(166,"pre"),FN(167,"              "),cD(168,"code",33),FN(169,`
            `),nf()()()(),ya(170,"div",23)(171,"app-code-view",24)(172,"h4",25),FN(173," Open Method "),nf(),ya(174,"div",26)(175,"mat-form-field",27)(176,"mat-label"),FN(177,"Choose a date"),nf(),cD(178,"input",28),ya(179,"mat-hint"),FN(180,"MM/DD/YYYY"),nf(),cD(181,"mat-datepicker",null,7),nf(),ya(183,"button",50),mD("click",function(){kh(v);let o=dN(182);return Ph$1(o.open())}),FN(184," Open "),nf()(),ya(185,"div",30)(186,"pre"),FN(187,"              "),cD(188,"code",31),FN(189,`
            `),nf()(),ya(190,"div",32)(191,"pre"),FN(192,"              "),cD(193,"code",33),FN(194,`
            `),nf()()()(),ya(195,"div",23)(196,"app-code-view",24)(197,"h4",25),FN(198," Custom Icon "),nf(),ya(199,"div",26)(200,"mat-form-field",27)(201,"mat-label"),FN(202,"Choose a date"),nf(),cD(203,"input",28),ya(204,"mat-hint"),FN(205,"MM/DD/YYYY"),nf(),ya(206,"mat-datepicker-toggle",29)(207,"mat-icon",51),FN(208,"keyboard_arrow_down"),nf()(),cD(209,"mat-datepicker",null,8),nf()(),ya(211,"div",30)(212,"pre"),FN(213,"              "),cD(214,"code",31),FN(215,`
            `),nf()(),ya(216,"div",32)(217,"pre"),FN(218,"              "),cD(219,"code",33),FN(220,`
            `),nf()()()(),ya(221,"div",23)(222,"app-code-view",24)(223,"h4",25),FN(224," Custom Date Classes "),nf(),ya(225,"div",26)(226,"mat-form-field",27)(227,"mat-label"),FN(228,"Choose a date"),nf(),cD(229,"input",28),ya(230,"mat-hint"),FN(231,"MM/DD/YYYY"),nf(),cD(232,"mat-datepicker-toggle",29)(233,"mat-datepicker",52,9),nf()(),ya(235,"div",30)(236,"pre"),FN(237,"              "),cD(238,"code",31),FN(239,`
            `),nf()(),ya(240,"div",32)(241,"pre"),FN(242,"              "),cD(243,"code",33),FN(244,`
            `),nf()()()(),ya(245,"div",23)(246,"app-code-view",24)(247,"h4",25),FN(248," Pallete Colors "),nf(),ya(249,"div",26)(250,"mat-form-field",53)(251,"mat-label"),FN(252,"Inherited calendar color"),nf(),cD(253,"input",28),ya(254,"mat-hint"),FN(255,"MM/DD/YYYY"),nf(),cD(256,"mat-datepicker-toggle",29)(257,"mat-datepicker",null,10),nf(),ya(259,"mat-form-field",54)(260,"mat-label"),FN(261,"Custom calendar color"),nf(),cD(262,"input",28),ya(263,"mat-hint"),FN(264,"MM/DD/YYYY"),nf(),cD(265,"mat-datepicker-toggle",29)(266,"mat-datepicker",55,11),nf()(),ya(268,"div",30)(269,"pre"),FN(270,"              "),cD(271,"code",31),FN(272,`
            `),nf()(),ya(273,"div",32)(274,"pre"),FN(275,"              "),cD(276,"code",33),FN(277,`
            `),nf()()()(),ya(278,"div",23)(279,"app-code-view",24)(280,"h4",25),FN(281," Change Events "),nf(),ya(282,"div",26)(283,"mat-form-field",27)(284,"mat-label"),FN(285,"Input & change events"),nf(),ya(286,"input",56),mD("dateInput",function(o){return r.addEvent("input",o)})("dateChange",function(o){return r.addEvent("change",o)}),nf(),ya(287,"mat-hint"),FN(288,"MM/DD/YYYY"),nf(),cD(289,"mat-datepicker-toggle",29)(290,"mat-datepicker",null,12),nf(),ya(292,"div",57)(293,"h2",58),FN(294,"Logs:"),nf(),UM(295,Zo,2,1,"div",null,HM),nf()(),ya(297,"div",30)(298,"pre"),FN(299,"              "),cD(300,"code",31),FN(301,`
            `),nf()(),ya(302,"div",32)(303,"pre"),FN(304,"              "),cD(305,"code",33),FN(306,`
            `),nf()()()(),ya(307,"div",23)(308,"app-code-view",24)(309,"h4",25),FN(310," Disabled "),nf(),ya(311,"div",26)(312,"p")(313,"mat-form-field",27)(314,"mat-label"),FN(315,"Completely disabled"),nf(),cD(316,"input",59),ya(317,"mat-hint"),FN(318,"MM/DD/YYYY"),nf(),cD(319,"mat-datepicker-toggle",29)(320,"mat-datepicker",null,13),nf()(),ya(322,"p")(323,"mat-form-field",27)(324,"mat-label"),FN(325,"Popup disabled"),nf(),cD(326,"input",28),ya(327,"mat-hint"),FN(328,"MM/DD/YYYY"),nf(),cD(329,"mat-datepicker-toggle",60)(330,"mat-datepicker",null,14),nf()(),ya(332,"p")(333,"mat-form-field",27)(334,"mat-label"),FN(335,"Input disabled"),nf(),cD(336,"input",59),ya(337,"mat-hint"),FN(338,"MM/DD/YYYY"),nf(),cD(339,"mat-datepicker-toggle",29)(340,"mat-datepicker",61,15),nf()()(),ya(342,"div",30)(343,"pre"),FN(344,"              "),cD(345,"code",31),FN(346,`
            `),nf()(),ya(347,"div",32)(348,"pre"),FN(349,"              "),cD(350,"code",33),FN(351,`
            `),nf()()()(),ya(352,"div",23)(353,"app-code-view",24)(354,"h4",25),FN(355," Inline "),nf(),ya(356,"div",26)(357,"mat-card",62)(358,"mat-calendar",63),GD("selectedChange",function(o){return kh(v),jN(r.selected,o)||(r.selected=o),Ph$1(o)}),nf()(),ya(359,"p",64),FN(360),nf()(),ya(361,"div",30)(362,"pre"),FN(363,"              "),cD(364,"code",31),FN(365,`
            `),nf()(),ya(366,"div",32)(367,"pre"),FN(368,"              "),cD(369,"code",33),FN(370,`
            `),nf()()()(),ya(371,"div",23)(372,"app-code-view",24)(373,"h4",25),FN(374," Start Date "),nf(),ya(375,"div",26)(376,"mat-form-field",27)(377,"mat-label"),FN(378,"Choose a date"),nf(),cD(379,"input",28),ya(380,"mat-hint"),FN(381,"MM/DD/YYYY"),nf(),cD(382,"mat-datepicker-toggle",29)(383,"mat-datepicker",65,16),nf()(),ya(385,"div",30)(386,"pre"),FN(387,"              "),cD(388,"code",31),FN(389,`
            `),nf()(),ya(390,"div",32)(391,"pre"),FN(392,"              "),cD(393,"code",33),FN(394,`
            `),nf()()()(),ya(395,"div",23)(396,"app-code-view",24)(397,"h4",25),FN(398," Touch Ui "),nf(),ya(399,"div",26)(400,"mat-form-field",27)(401,"mat-label"),FN(402,"Choose a date"),nf(),cD(403,"input",28),ya(404,"mat-hint"),FN(405,"MM/DD/YYYY"),nf(),cD(406,"mat-datepicker-toggle",29)(407,"mat-datepicker",66,17),nf()(),ya(409,"div",30)(410,"pre"),FN(411,"              "),cD(412,"code",31),FN(413,`
            `),nf()(),ya(414,"div",32)(415,"pre"),FN(416,"              "),cD(417,"code",33),FN(418,`
            `),nf()()()()()()();}if(U&2){let v=dN(19),a=dN(45),o=dN(71),s=dN(101),l=dN(117),p=dN(148),g=dN(159),u=dN(182),x=dN(210),M=dN(234),A=dN(258),I=dN(267),k=dN(291),F=dN(321),Y=dN(331),D=dN(341),j=dN(384),H=dN(408);sS(7),aD("isTitle",true),sS(7),aD("matDatepicker",v),sS(3),aD("for",v),sS(6),aD("highlight",r.codeForBasicDatepicker),sS(5),aD("highlightAuto",r.codeForBasicDatepickerTs),sS(3),aD("isTitle",true),sS(7),aD("rangePicker",a),sS(5),aD("for",a),sS(6),aD("highlight",r.codeForCustomSelectionDatepicker),sS(5),aD("highlightAuto",r.codeForCustomSelectionDatepickerTs),sS(3),aD("isTitle",true),sS(7),aD("formGroup",r.range)("rangePicker",o),sS(),r_(),sS(),r_(),sS(3),aD("for",o),sS(3),BM(r.range.controls.start.hasError("matStartDateInvalid")?72:-1),sS(),BM(r.range.controls.end.hasError("matEndDateInvalid")?73:-1),sS(3),uf(" Selected range: ",cA(77,91,r.range.value)," "),sS(5),aD("highlight",r.codeForFormsIntegrationDatepicker),sS(5),aD("highlightAuto",r.codeForFormsIntegrationDatepickerTs),sS(3),aD("isTitle",true),sS(7),aD("matDatepicker",s),sS(3),aD("for",s),sS(11),aD("rangePicker",l),sS(5),aD("for",l),sS(11),aD("highlight",r.codeForActionButtonsDatepicker),sS(5),aD("highlightAuto",r.codeForActionButtonsDatepickerTs),sS(3),aD("isTitle",true),sS(7),aD("formGroup",r.campaignOne)("rangePicker",p)("comparisonStart",r.campaignTwo.value.start)("comparisonEnd",r.campaignTwo.value.end),sS(),r_(),sS(),r_(),sS(3),aD("for",p),sS(6),aD("formGroup",r.campaignTwo)("rangePicker",g)("comparisonStart",r.campaignOne.value.start)("comparisonEnd",r.campaignOne.value.end),sS(),r_(),sS(),r_(),sS(),aD("for",g),sS(8),aD("highlight",r.codeForDateRangePickerDatepicker),sS(5),aD("highlightAuto",r.codeForDateRangePickerDatepickerTs),sS(3),aD("isTitle",true),sS(7),aD("matDatepicker",u),sS(10),aD("highlight",r.codeForOpenMethodDatepicker),sS(5),aD("highlightAuto",r.codeForOpenMethodDatepickerTs),sS(3),aD("isTitle",true),sS(7),aD("matDatepicker",x),sS(3),aD("for",x),sS(8),aD("highlight",r.codeForCustomIconDatepicker),sS(5),aD("highlightAuto",r.codeForCustomIconDatepickerTs),sS(3),aD("isTitle",true),sS(7),aD("matDatepicker",M),sS(3),aD("for",M),sS(),aD("dateClass",r.dateClass),sS(5),aD("highlight",r.codeForCustomDateClassesDatepicker),sS(5),aD("highlightAuto",r.codeForCustomDateClassesDatepickerTs),sS(3),aD("isTitle",true),sS(7),aD("matDatepicker",A),sS(3),aD("for",A),sS(6),aD("matDatepicker",I),sS(3),aD("for",I),sS(6),aD("highlight",r.codeForPalleteColorsDatepicker),sS(5),aD("highlightAuto",r.codeForPalleteColorsDatepickerTs),sS(3),aD("isTitle",true),sS(7),aD("matDatepicker",k),sS(3),aD("for",k),sS(6),$M(r.events),sS(5),aD("highlight",r.codeForChangeEventsDatepicker),sS(5),aD("highlightAuto",r.codeForChangeEventsDatepickerTs),sS(3),aD("isTitle",true),sS(8),aD("matDatepicker",F),sS(3),aD("for",F),sS(7),aD("matDatepicker",Y),sS(3),aD("for",Y),sS(7),aD("matDatepicker",D),sS(3),aD("for",D),sS(6),aD("highlight",r.codeForDisabledDatepicker),sS(5),aD("highlightAuto",r.codeForDisabledDatepickerTs),sS(3),aD("isTitle",true),sS(5),$D("selected",r.selected),sS(2),uf(" Selected date: ",r.selected," "),sS(4),aD("highlight",r.codeForInlineDatepicker),sS(5),aD("highlightAuto",r.codeForInlineDatepickerTs),sS(3),aD("isTitle",true),sS(7),aD("matDatepicker",j),sS(3),aD("for",j),sS(),aD("startAt",r.startDate),sS(5),aD("highlight",r.codeForStartDateDatepicker),sS(5),aD("highlightAuto",r.codeForStartDateDatepickerTs),sS(3),aD("isTitle",true),sS(7),aD("matDatepicker",H),sS(3),aD("for",H),sS(6),aD("highlight",r.codeForTouchUIDatepicker),sS(5),aD("highlightAuto",r.codeForTouchUIDatepickerTs);}},dependencies:[Eg,Zi,Ld,La,go$1,_o$1,fo$1,zd,Nd,Hd,Gd,Yd,jd,Oa,tr,nr,pd,_d,Jp,Eb,Db,Mb,Kf,ka,Vh,jo$1,Dh,Sh,Ph,Ut,Ll,MI,$t,Na,oe,he,le,_,Ix],styles:[`button.example-custom-date-class{background:var(--mat-sys-primary);border-radius:100%}button.example-custom-date-class .mat-calendar-body-cell-content{color:var(--color-white)}
`],encapsulation:2});}}return O})();var Hn=`  import { Component } from '@angular/core';
import { MaterialModule } from '../../../material.module';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatCheckboxModule } from '@angular/material/checkbox';

@Component({
  selector: 'app-form-horizontal',
  imports: [
    MaterialModule,
    MatFormFieldModule,
    MatInputModule,
    MatCheckboxModule,
  ],
  templateUrl: './form-horizontal.component.html',
})
export class AppFormHorizontalComponent {
  constructor() {}
 
}

`,Yn=`  import { Component } from '@angular/core';
import { MaterialModule } from '../../../material.module';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { TablerIconComponent } from 'angular-tabler-icons';

@Component({
  selector: 'app-form-horizontal',
  imports: [
    MaterialModule,
    MatFormFieldModule,
    MatInputModule,
    MatCheckboxModule,
    TablerIconComponent
  ],
  templateUrl: './form-horizontal.component.html',
})
export class AppFormHorizontalComponent {
  constructor() {}
 
}

`,Ci=`  import { Component } from '@angular/core';
import { MaterialModule } from '../../../material.module';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { TablerIconComponent } from 'angular-tabler-icons';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { provideNativeDateAdapter } from '@angular/material/core';

@Component({
  selector: 'app-form-horizontal',
  imports: [
    MaterialModule,
    MatFormFieldModule,
    MatInputModule,
    MatCheckboxModule,
    TablerIconComponent,
    MatDatepickerModule
  ],
  templateUrl: './form-horizontal.component.html',
  providers: [provideNativeDateAdapter()],
})
export class AppFormHorizontalComponent {
  constructor() {}
 
}

`,Ii=`  import { Component } from '@angular/core';
import { MaterialModule } from '../../../material.module';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { TablerIconComponent } from 'angular-tabler-icons';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { provideNativeDateAdapter } from '@angular/material/core';

@Component({
  selector: 'app-form-horizontal',
  imports: [
    MaterialModule,
    MatFormFieldModule,
    MatInputModule,
    MatCheckboxModule,
    TablerIconComponent,
    MatDatepickerModule
  ],
  templateUrl: './form-horizontal.component.html',
  providers: [provideNativeDateAdapter()],
})
export class AppFormHorizontalComponent {
  constructor() {}

   step = 0;

  setStep(index: number) {
    this.step = index;
  }

  nextStep() {
    this.step++;
  }

  prevStep() {
    this.step--;
  }

  panelOpenState = false;
 
}

`;var Gn=`    <form>
          <div class="grid grid-cols-12 sm:gap-6">
            <div class="col-span-12 sm:col-span-4 flex items-center">
              <mat-label class="text-sm font-semibold block mb-2">Name</mat-label>
            </div>
            <div class="col-span-12 sm:col-span-8">
              <mat-form-field appearance="outline" class="w-full">
                <input matInput placeholder="John Deo" />
              </mat-form-field>
            </div>
          </div>
          <div class="grid grid-cols-12 sm:gap-6">
            <div class="col-span-12 sm:col-span-4 flex items-center">
              <mat-label class="text-sm font-semibold block mb-2"
                >Company</mat-label
              >
            </div>
            <div class="col-span-12 sm:col-span-8">
              <mat-form-field appearance="outline" class="w-full">
                <input matInput placeholder="ACME Inc." />
              </mat-form-field>
            </div>
          </div>
          <div class="grid grid-cols-12 sm:gap-6">
            <div class="col-span-12 sm:col-span-4 flex items-center">
              <mat-label class="text-sm font-semibold block mb-2">Email</mat-label>
            </div>
            <div class="col-span-12 sm:col-span-8">
              <mat-form-field appearance="outline" class="w-full">
                <input matInput placeholder="john.deo" type="email" />
                <span matTextSuffix>&#64;exmaple.com</span>
              </mat-form-field>
            </div>
          </div>
          <div class="grid grid-cols-12 sm:gap-6">
            <div class="col-span-12 sm:col-span-4 flex items-center">
              <mat-label class="text-sm font-semibold block mb-2"
                >Phone No</mat-label
              >
            </div>
            <div class="col-span-12 sm:col-span-8">
              <mat-form-field appearance="outline" class="w-full">
                <input matInput placeholder="123 4561 123" />
              </mat-form-field>
            </div>
          </div>
          <div class="grid grid-cols-12 sm:gap-6">
            <div class="col-span-12 sm:col-span-4 flex items-center">
              <mat-label class="text-sm font-semibold block mb-2"
                >Message
              </mat-label>
            </div>
            <div class="col-span-12 sm:col-span-8">
              <mat-form-field appearance="outline" class="w-full">
                <textarea
                  rows="5"
                  matInput
                  placeholder="Hi, Do you have a moment to talk Deo ?"
                ></textarea>
              </mat-form-field>
            </div>
          </div>
          <div class="grid grid-cols-12 sm:gap-6 justify-end">
            <div class="col-span-12 sm:col-span-8">
              <button mat-flat-button>Send</button>
            </div>
          </div>
        </form>
`,jn=`    <form>
          <div class="grid grid-cols-12 sm:gap-6">
            <div class="col-span-12 sm:col-span-4 flex items-center">
              <mat-label class="text-sm font-semibold block mb-2">Name</mat-label>
            </div>
            <div class="col-span-12 sm:col-span-8">
              <mat-form-field appearance="outline" class="w-full">
                <input matInput placeholder="John Deo" />
                <mat-icon matPrefix class="opacity-50">
                  <i-tabler name="user" class="size-5! flex"></i-tabler>
                </mat-icon>
              </mat-form-field>
            </div>
          </div>
          <div class="grid grid-cols-12 sm:gap-6">
            <div class="col-span-12 sm:col-span-4 flex items-center">
              <mat-label class="text-sm font-semibold block mb-2"
                >Company</mat-label
              >
            </div>
            <div class="col-span-12 sm:col-span-8">
              <mat-form-field appearance="outline" class="w-full">
                <input matInput placeholder="ACME Inc." />
                <mat-icon matPrefix class="opacity-50">
                  <i-tabler
                    name="building-arch"
                    class="size-5! flex"
                  ></i-tabler>
                </mat-icon>
              </mat-form-field>
            </div>
          </div>
          <div class="grid grid-cols-12 sm:gap-6">
            <div class="col-span-12 sm:col-span-4 flex items-center">
              <mat-label class="text-sm font-semibold block mb-2">Email</mat-label>
            </div>
            <div class="col-span-12 sm:col-span-8">
              <mat-form-field appearance="outline" class="w-full">
                <input matInput placeholder="john.deo" type="email" />
                <mat-icon matPrefix class="opacity-50">
                  <i-tabler name="mail" class="size-5! flex"></i-tabler>
                </mat-icon>
              </mat-form-field>
            </div>
          </div>
          <div class="grid grid-cols-12 sm:gap-6">
            <div class="col-span-12 sm:col-span-4 flex items-center">
              <mat-label class="text-sm font-semibold block mb-2"
                >Phone No</mat-label
              >
            </div>
            <div class="col-span-12 sm:col-span-8">
              <mat-form-field appearance="outline" class="w-full">
                <input matInput placeholder="123 4561 123" />
                <mat-icon matPrefix class="opacity-50">
                  <i-tabler name="phone" class="size-5! flex"></i-tabler>
                </mat-icon>
              </mat-form-field>
            </div>
          </div>
          <div class="grid grid-cols-12 sm:gap-6">
            <div class="col-span-12 sm:col-span-4 flex items-center">
              <mat-label class="text-sm font-semibold block mb-2"
                >Message
              </mat-label>
            </div>
            <div class="col-span-12 sm:col-span-8">
              <mat-form-field appearance="outline" class="w-full">
                <textarea
                  rows="5"
                  matInput
                  placeholder="Hi, Do you have a moment to talk Deo ?"
                ></textarea>
                <mat-icon matPrefix class="opacity-50">
                  <i-tabler name="message-2" class="size-5! flex"></i-tabler>
                </mat-icon>
              </mat-form-field>
            </div>
          </div>
          <div class="grid grid-cols-12 sm:gap-6 justify-end">
            <div class="col-span-12 sm:col-span-8">
              <button mat-flat-button>Send</button>
            </div>
          </div>
        </form>
`,Vn=`    <mat-card>
          <mat-card-content>
            <h4 class="text-base font-semibold mb-4">Account Details</h4>

            <div class="grid grid-cols-12 sm:gap-6">
              <div class="col-span-12 sm:col-span-4 flex items-center">
                <mat-label class="text-sm font-semibold block mb-2"
                  >Username
                </mat-label>
              </div>
              <div class="col-span-12 sm:col-span-8">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="John Deo" />
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 sm:gap-6">
              <div class="col-span-12 sm:col-span-4 flex items-center">
                <mat-label class="text-sm font-semibold block mb-2"
                  >Email</mat-label
                >
              </div>
              <div class="col-span-12 sm:col-span-8">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="john.deo" type="email" />
                  <span matTextSuffix>&#64;exmaple.com</span>
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 sm:gap-6">
              <div class="col-span-12 sm:col-span-4 flex items-center">
                <mat-label class="text-sm font-semibold block mb-2"
                  >Password
                </mat-label>
              </div>
              <div class="col-span-12 sm:col-span-8">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput [type]="hide ? 'password' : 'text'" />
                  <button
                    mat-icon-button
                    matSuffix
                    (click)="hide = !hide"
                    [attr.aria-label]="'Hide password'"
                    [attr.aria-pressed]="hide"
                  >
                    <mat-icon class="opacity-50">{{
                      hide ? "visibility_off" : "visibility"
                    }}</mat-icon>
                  </button>
                </mat-form-field>
              </div>
            </div>
          </mat-card-content>
          <mat-card-content class="border-t border-border">
            <h4 class="text-base font-semibold mb-4">Personal Info</h4>
            <div class="grid grid-cols-12 sm:gap-6">
              <div class="col-span-12 sm:col-span-4 flex items-center">
                <mat-label class="text-sm font-semibold block mb-2"
                  >Full Name
                </mat-label>
              </div>
              <div class="col-span-12 sm:col-span-8">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="John Deo" />
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 sm:gap-6">
              <div class="col-span-12 sm:col-span-4 flex items-center">
                <mat-label class="text-sm font-semibold block mb-2"
                  >Country
                </mat-label>
              </div>
              <div class="col-span-12 sm:col-span-8">
                <mat-form-field appearance="outline" class="w-full">
                  <mat-select value="0">
                    <mat-option value="0"></mat-option>
                    <mat-option value="1">India</mat-option>
                    <mat-option value="2">Africa</mat-option>
                    <mat-option value="3">United Kingdom</mat-option>
                  </mat-select>
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 sm:gap-6">
              <div class="col-span-12 sm:col-span-4 flex items-center">
                <mat-label class="text-sm font-semibold block mb-2"
                  >Birth Date
                </mat-label>
              </div>
              <div class="col-span-12 sm:col-span-8">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput [matDatepicker]="birthpicker" />
                  <mat-datepicker-toggle
                    matIconSuffix
                    [for]="birthpicker"
                  ></mat-datepicker-toggle>
                  <mat-datepicker #birthpicker></mat-datepicker>
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 sm:gap-6">
              <div class="col-span-12 sm:col-span-4 flex items-center">
                <mat-label class="text-sm font-semibold block mb-2"
                  >Phone no
                </mat-label>
              </div>
              <div class="col-span-12 sm:col-span-8">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="123 4567 123" />
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 sm:gap-6 justify-end">
              <div class="col-span-12 sm:col-span-8">
                <button mat-flat-button>Submit</button>
                <button mat-flat-button class="bg-error text-white! ms-2">
                  Cancel
                </button>
              </div>
            </div>
          </mat-card-content>
        </mat-card>
`,Wn=`    <mat-card>
          <mat-card-content>
            <h4 class="text-base m-0 font-semibold mb-4">Account Details</h4>

            <div class="grid grid-cols-12 sm:gap-6">
              <div
                class="col-span-12 sm:col-span-4 flex items-center justify-end"
              >
                <mat-label class="text-sm font-semibold block mb-2"
                  >Username
                </mat-label>
              </div>
              <div class="col-span-12 sm:col-span-8">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="John Deo" />
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 sm:gap-6">
              <div
                class="col-span-12 sm:col-span-4 flex items-center justify-end"
              >
                <mat-label class="text-sm font-semibold block mb-2"
                  >Email</mat-label
                >
              </div>
              <div class="col-span-12 sm:col-span-8">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="john.deo" type="email" />
                  <span matTextSuffix>&#64;exmaple.com</span>
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 sm:gap-6">
              <div
                class="col-span-12 sm:col-span-4 flex items-center justify-end"
              >
                <mat-label class="text-sm font-semibold block mb-2"
                  >Password
                </mat-label>
              </div>
              <div class="col-span-12 sm:col-span-8">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput [type]="alignhide ? 'password' : 'text'" />
                  <button
                    mat-icon-button
                    matSuffix
                    (click)="alignhide = !alignhide"
                    [attr.aria-label]="'Hide password'"
                    [attr.aria-pressed]="alignhide"
                  >
                    <mat-icon class="opacity-50">{{
                      alignhide ? "visibility_off" : "visibility"
                    }}</mat-icon>
                  </button>
                </mat-form-field>
              </div>
            </div>
          </mat-card-content>
          <mat-card-content class="border-t border-border">
            <h4 class="text-base m-0 font-semibold mb-4">Personal Info</h4>
            <div class="grid grid-cols-12 sm:gap-6">
              <div
                class="col-span-12 sm:col-span-4 flex items-center justify-end"
              >
                <mat-label class="text-sm font-semibold block mb-2"
                  >Full Name
                </mat-label>
              </div>
              <div class="col-span-12 sm:col-span-8">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="John Deo" />
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 sm:gap-6">
              <div
                class="col-span-12 sm:col-span-4 flex items-center justify-end"
              >
                <mat-label class="text-sm font-semibold block mb-2"
                  >Country
                </mat-label>
              </div>
              <div class="col-span-12 sm:col-span-8">
                <mat-form-field appearance="outline" class="w-full">
                  <mat-select value="0">
                    <mat-option value="0"></mat-option>
                    <mat-option value="1">India</mat-option>
                    <mat-option value="2">Africa</mat-option>
                    <mat-option value="3">United Kingdom</mat-option>
                  </mat-select>
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 sm:gap-6">
              <div
                class="col-span-12 sm:col-span-4 flex items-center justify-end"
              >
                <mat-label class="text-sm font-semibold block mb-2"
                  >Birth Date
                </mat-label>
              </div>
              <div class="col-span-12 sm:col-span-8">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput [matDatepicker]="birthpicker2" />
                  <mat-datepicker-toggle
                    matIconSuffix
                    [for]="birthpicker2"
                  ></mat-datepicker-toggle>
                  <mat-datepicker #birthpicker2></mat-datepicker>
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 sm:gap-6">
              <div
                class="col-span-12 sm:col-span-4 flex items-center justify-end"
              >
                <mat-label class="text-sm font-semibold block mb-2"
                  >Phone no
                </mat-label>
              </div>
              <div class="col-span-12 sm:col-span-8">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="123 4567 123" />
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 sm:gap-6 justify-end">
              <div class="col-span-12 sm:col-span-8">
                <button mat-flat-button>Submit</button>
                <button mat-flat-button class="bg-error text-white! ms-2">
                  Cancel
                </button>
              </div>
            </div>
          </mat-card-content>
        </mat-card>
`,Zn=`    <mat-accordion>
      <mat-expansion-panel
        class="cardWithShadow"
        [expanded]="step === 0"
        (opened)="panelOpenState = true"
        (closed)="panelOpenState = false"
        hideToggle
      >
        <mat-expansion-panel-header>
          <mat-panel-title class="font-semibold text-base"
            >Delivery Address
          </mat-panel-title>
        </mat-expansion-panel-header>

        <div class="grid grid-cols-12 sm:gap-6">
          <div class="col-span-12 lg:col-span-6 sm:col-span-6">
            <div class="grid grid-cols-12 sm:gap-6">
              <div
                class="col-span-12 sm:col-span-4 flex items-center justify-end"
              >
                <mat-label class="text-sm font-semibold block mb-2"
                  >Full Name
                </mat-label>
              </div>
              <div class="col-span-12 sm:col-span-8">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="John Deo" />
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 sm:gap-6">
              <div
                class="col-span-12 sm:col-span-4 flex items-center justify-end"
              >
                <mat-label class="text-sm font-semibold block mb-2"
                  >Address
                </mat-label>
              </div>
              <div class="col-span-12 sm:col-span-8">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="150 Foot Ring Road" />
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 sm:gap-6">
              <div
                class="col-span-12 sm:col-span-4 flex items-center justify-end"
              >
                <mat-label class="text-sm font-semibold block mb-2"
                  >City
                </mat-label>
              </div>
              <div class="col-span-12 sm:col-span-8">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="Jackson" />
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 sm:gap-6">
              <div
                class="col-span-12 sm:col-span-4 flex items-center justify-end"
              >
                <mat-label class="text-sm font-semibold block mb-2"
                  >Address Type
                </mat-label>
              </div>
              <div class="col-span-12 sm:col-span-8">
                <mat-radio-group aria-label="Select an option" class="mt-2">
                  <mat-radio-button value="1" color="primary"
                    >Home (All day delivery)</mat-radio-button
                  >
                  <mat-radio-button value="2" color="primary"
                    >Office (Delivery between 10 AM - 5 PM)</mat-radio-button
                  >
                </mat-radio-group>
              </div>
            </div>
          </div>
          <div class="col-span-12 lg:col-span-6 sm:col-span-6">
            <div class="grid grid-cols-12 sm:gap-6">
              <div
                class="col-span-12 sm:col-span-4 flex items-center justify-end"
              >
                <mat-label class="text-sm font-semibold block mb-2"
                  >Phone
                </mat-label>
              </div>
              <div class="col-span-12 sm:col-span-8">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="123 4561 213" />
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 sm:gap-6">
              <div
                class="col-span-12 sm:col-span-4 flex items-center justify-end"
              >
                <mat-label class="text-sm font-semibold block mb-2"
                  >Pincode
                </mat-label>
              </div>
              <div class="col-span-12 sm:col-span-8">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="630012" />
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 sm:gap-6">
              <div
                class="col-span-12 sm:col-span-4 flex items-center justify-end"
              >
                <mat-label class="text-sm font-semibold block mb-2"
                  >Landmark
                </mat-label>
              </div>
              <div class="col-span-12 sm:col-span-8">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="Nr. wall street" />
                </mat-form-field>
              </div>
            </div>
          </div>
        </div>

        <mat-action-row>
          <button mat-flat-button (click)="nextStep()">Next</button>
        </mat-action-row>
      </mat-expansion-panel>

      <mat-expansion-panel
        class="cardWithShadow"
        [expanded]="step === 1"
        (opened)="panelOpenState = true"
        (closed)="panelOpenState = false"
        hideToggle
      >
        <mat-expansion-panel-header>
          <mat-panel-title class="font-semibold text-base"
            >Delivery Options
          </mat-panel-title>
        </mat-expansion-panel-header>

        <mat-radio-group aria-label="Select an option" class="mt-2">
          <mat-radio-button value="1" color="primary"
            >Standard 3-5 Days</mat-radio-button
          >
          <mat-radio-button value="2" color="primary">Express</mat-radio-button>
          <mat-radio-button value="3" color="primary"
            >Overnight</mat-radio-button
          >
        </mat-radio-group>

        <mat-action-row>
          <button
            mat-flat-button
            class="bg-error text-white!"
            (click)="prevStep()"
          >
            Previous
          </button>
          <button mat-flat-button (click)="nextStep()">Next</button>
        </mat-action-row>
      </mat-expansion-panel>

      <mat-expansion-panel
        class="cardWithShadow"
        [expanded]="step === 2"
        (opened)="panelOpenState = true"
        (closed)="panelOpenState = false"
        hideToggle
      >
        <mat-expansion-panel-header>
          <mat-panel-title class="font-semibold text-base"
            >Payment Method
          </mat-panel-title>
        </mat-expansion-panel-header>

        <mat-radio-group aria-label="Select an option" class="mt-2">
          <mat-radio-button value="1" color="primary"
            >Credit/Debit/ATM Card
          </mat-radio-button>
          <mat-radio-button value="2" color="primary"
            >Cash on Delivery</mat-radio-button
          >
        </mat-radio-group>

        <div class="grid grid-cols-12 sm:gap-6 mt-3">
          <div class="col-span-12 sm:col-span-9">
            <!-- input -->
            <mat-label class="text-sm font-semibold mb-2 block"
              >Card Number</mat-label
            >
            <mat-form-field appearance="outline" class="w-full" color="primary">
              <input matInput type="text" placeholder="123 200 540 620" />
            </mat-form-field>
            <div class="grid grid-cols-12 sm:gap-6 mt-3">
              <div class="col-span-12 sm:col-span-6">
                <!-- input -->
                <mat-label class="text-sm font-semibold mb-2 block">Name</mat-label>
                <mat-form-field
                  appearance="outline"
                  class="w-full"
                >
                  <input matInput type="text" placeholder="John Deo" />
                </mat-form-field>
              </div>
              <div class="col-span-12 sm:col-span-3">
                <!-- input -->
                <mat-label class="text-sm font-semibold mb-2 block"
                  >Exp. Date</mat-label
                >
                <mat-form-field
                  appearance="outline"
                  class="w-full"
                >
                  <input matInput type="text" placeholder="MM/YY" />
                </mat-form-field>
              </div>
              <div class="col-span-12 sm:col-span-3">
                <!-- input -->
                <mat-label class="text-sm font-semibold mb-2 block"
                  >CCV Code</mat-label
                >
                <mat-form-field
                  appearance="outline"
                  class="w-full"
                >
                  <input matInput type="text" placeholder="2501" />
                  <mat-icon matSuffix class="opacity-50">
                    <i-tabler
                      name="info-square-rounded"
                      class="size-5! flex"
                    ></i-tabler>
                  </mat-icon>
                </mat-form-field>
              </div>
            </div>
          </div>
        </div>

        <mat-action-row>
          <button
            mat-flat-button
            class="bg-error text-white!"
            (click)="prevStep()"
          >
            Previous
          </button>
          <button mat-flat-button (click)="nextStep()">End</button>
        </mat-action-row>
      </mat-expansion-panel>
    </mat-accordion>
`,Kn=`    <mat-card class="cardWithShadow">
      <mat-tab-group
        mat-stretch-tabs="false"
        mat-align-tabs="start"
        animationDuration="0ms"
      >
        <mat-tab label="Personal Info">
          <mat-card-content>
            <div class="grid grid-cols-12 sm:gap-6">
              <div class="col-span-12 lg:col-span-6">
                <div class="grid grid-cols-12 sm:gap-6">
                  <div class="col-span-12 sm:col-span-3 flex items-center">
                    <mat-label class="text-sm font-semibold block mb-2"
                      >First Name
                    </mat-label>
                  </div>
                  <div class="col-span-12 sm:col-span-9">
                    <mat-form-field appearance="outline" class="w-full">
                      <input matInput placeholder="John" />
                    </mat-form-field>
                  </div>
                </div>
                <div class="grid grid-cols-12 sm:gap-6">
                  <div class="col-span-12 sm:col-span-3 flex items-center">
                    <mat-label class="text-sm font-semibold block mb-2"
                      >Country
                    </mat-label>
                  </div>
                  <div class="col-span-12 sm:col-span-9">
                    <mat-form-field appearance="outline" class="w-full">
                      <mat-select value="1">
                        <mat-option value="1"></mat-option>
                        <mat-option value="in">India</mat-option>
                        <mat-option value="fr">France</mat-option>
                        <mat-option value="af">Africa</mat-option>
                      </mat-select>
                    </mat-form-field>
                  </div>
                </div>
                <div class="grid grid-cols-12 sm:gap-6">
                  <div class="col-span-12 sm:col-span-3 flex items-center">
                    <mat-label class="text-sm font-semibold block mb-2"
                      >Birth Date
                    </mat-label>
                  </div>
                  <div class="col-span-12 sm:col-span-9">
                    <mat-form-field appearance="outline" class="w-full">
                      <input matInput [matDatepicker]="birthpicker3" />
                      <mat-datepicker-toggle
                        matIconSuffix
                        [for]="birthpicker3"
                      ></mat-datepicker-toggle>
                      <mat-datepicker #birthpicker3></mat-datepicker>
                    </mat-form-field>
                  </div>
                </div>
              </div>
              <div class="col-span-12 lg:col-span-6">
                <div class="grid grid-cols-12 sm:gap-6">
                  <div class="col-span-12 sm:col-span-3 flex items-center">
                    <mat-label class="text-sm font-semibold block mb-2"
                      >Last Name
                    </mat-label>
                  </div>
                  <div class="col-span-12 sm:col-span-9">
                    <mat-form-field appearance="outline" class="w-full">
                      <input matInput placeholder="Deo" />
                    </mat-form-field>
                  </div>
                </div>
                <div class="grid grid-cols-12 sm:gap-6">
                  <div class="col-span-12 sm:col-span-3 flex items-center">
                    <mat-label class="text-sm font-semibold block mb-2"
                      >Language
                    </mat-label>
                  </div>
                  <div class="col-span-12 sm:col-span-9">
                    <mat-form-field appearance="outline" class="w-full">
                      <mat-select value="en">
                        <mat-option value="en">English</mat-option>
                        <mat-option value="fr">French</mat-option>
                      </mat-select>
                    </mat-form-field>
                  </div>
                </div>
                <div class="grid grid-cols-12 sm:gap-6">
                  <div class="col-span-12 sm:col-span-3 flex items-center">
                    <mat-label class="text-sm font-semibold block mb-2"
                      >Phone no
                    </mat-label>
                  </div>
                  <div class="col-span-12 sm:col-span-9">
                    <mat-form-field appearance="outline" class="w-full">
                      <input matInput placeholder="123 4560 123" />
                    </mat-form-field>
                  </div>
                </div>
              </div>
            </div>
            <div class="mt-3 text-right rtl:text-left">
              <button mat-flat-button>Submit</button>
              <button mat-flat-button class="bg-error text-white! ms-2">
                Cancel
              </button>
            </div>
          </mat-card-content>
        </mat-tab>
        <mat-tab label="Account Details">
          <mat-card-content>
            <div class="grid grid-cols-12 sm:gap-6">
              <div class="col-span-12 lg:col-span-6">
                <div class="grid grid-cols-12 sm:gap-6">
                  <div class="col-span-12 sm:col-span-3 flex items-center">
                    <mat-label class="text-sm font-semibold block mb-2"
                      >Username
                    </mat-label>
                  </div>
                  <div class="col-span-12 sm:col-span-9">
                    <mat-form-field appearance="outline" class="w-full">
                      <input matInput placeholder="John.Deo" />
                    </mat-form-field>
                  </div>
                </div>
                <div class="grid grid-cols-12 sm:gap-6">
                  <div class="col-span-12 sm:col-span-3 flex items-center">
                    <mat-label class="text-sm font-semibold block mb-2"
                      >Password
                    </mat-label>
                  </div>
                  <div class="col-span-12 sm:col-span-9">
                    <mat-form-field appearance="outline" class="w-full">
                      <input matInput [type]="hide2 ? 'password' : 'text'" />
                      <button
                        mat-icon-button
                        matSuffix
                        (click)="hide2 = !hide2"
                        [attr.aria-label]="'Hide password'"
                        [attr.aria-pressed]="hide2"
                      >
                        <mat-icon class="opacity-50">{{
                          hide2 ? "visibility_off" : "visibility"
                        }}</mat-icon>
                      </button>
                    </mat-form-field>
                  </div>
                </div>
              </div>
              <div class="col-span-12 lg:col-span-6">
                <div class="grid grid-cols-12 sm:gap-6">
                  <div class="col-span-12 sm:col-span-3 flex items-center">
                    <mat-label class="text-sm font-semibold block mb-2"
                      >Email
                    </mat-label>
                  </div>
                  <div class="col-span-12 sm:col-span-9">
                    <mat-form-field appearance="outline" class="w-full">
                      <input matInput placeholder="john.deo" />
                      <span matTextSuffix>&#64;exmaple.com</span>
                    </mat-form-field>
                  </div>
                </div>
                <div class="grid grid-cols-12 sm:gap-6">
                  <div class="col-span-12 sm:col-span-3 flex items-center">
                    <mat-label class="text-sm font-semibold block mb-2"
                      >Confirm
                    </mat-label>
                  </div>
                  <div class="col-span-12 sm:col-span-9">
                    <mat-form-field appearance="outline" class="w-full">
                      <input matInput [type]="hide ? 'password' : 'text'" />
                      <button
                        mat-icon-button
                        matSuffix
                        (click)="conhide = !conhide"
                        [attr.aria-label]="'Hide password'"
                        [attr.aria-pressed]="conhide"
                      >
                        <mat-icon class="opacity-50">{{
                          conhide ? "visibility_off" : "visibility"
                        }}</mat-icon>
                      </button>
                    </mat-form-field>
                  </div>
                </div>
              </div>
            </div>
            <div class="mt-3 text-right rtl:text-left">
              <button mat-flat-button>Submit</button>
              <button mat-flat-button class="bg-error text-white! ms-2">
                Cancel
              </button>
            </div>
          </mat-card-content>
        </mat-tab>
        <mat-tab label="Social Links">
          <mat-card-content>
            <div class="grid grid-cols-12 sm:gap-6">
              <div class="col-span-12 lg:col-span-6">
                <div class="grid grid-cols-12 sm:gap-6">
                  <div class="col-span-12 sm:col-span-3 flex items-center">
                    <mat-label class="text-sm font-semibold block mb-2"
                      >Twitter
                    </mat-label>
                  </div>
                  <div class="col-span-12 sm:col-span-9">
                    <mat-form-field appearance="outline" class="w-full">
                      <input matInput placeholder="https://twitter.com/abc" />
                    </mat-form-field>
                  </div>
                </div>
              </div>
              <div class="col-span-12 lg:col-span-6">
                <div class="grid grid-cols-12 sm:gap-6">
                  <div class="col-span-12 sm:col-span-3 flex items-center">
                    <mat-label class="text-sm font-semibold block mb-2"
                      >Facebook
                    </mat-label>
                  </div>
                  <div class="col-span-12 sm:col-span-9">
                    <mat-form-field appearance="outline" class="w-full">
                      <input matInput placeholder="https://facebook.com/abc" />
                    </mat-form-field>
                  </div>
                </div>
              </div>
              <div class="col-span-12 lg:col-span-6">
                <div class="grid grid-cols-12 sm:gap-6">
                  <div class="col-span-12 sm:col-span-3 flex items-center">
                    <mat-label class="text-sm font-semibold block mb-2"
                      >Google
                    </mat-label>
                  </div>
                  <div class="col-span-12 sm:col-span-9">
                    <mat-form-field appearance="outline" class="w-full">
                      <input
                        matInput
                        placeholder="https://plus.google.com/abc"
                      />
                    </mat-form-field>
                  </div>
                </div>
              </div>
              <div class="col-span-12 lg:col-span-6">
                <div class="grid grid-cols-12 sm:gap-6">
                  <div class="col-span-12 sm:col-span-3 flex items-center">
                    <mat-label class="text-sm font-semibold block mb-2"
                      >Linkedin
                    </mat-label>
                  </div>
                  <div class="col-span-12 sm:col-span-9">
                    <mat-form-field appearance="outline" class="w-full">
                      <input matInput placeholder="https://linkedin.com/abc" />
                    </mat-form-field>
                  </div>
                </div>
              </div>
              <div class="col-span-12 lg:col-span-6">
                <div class="grid grid-cols-12 sm:gap-6">
                  <div class="col-span-12 sm:col-span-3 flex items-center">
                    <mat-label class="text-sm font-semibold block mb-2"
                      >Instagram
                    </mat-label>
                  </div>
                  <div class="col-span-12 sm:col-span-9">
                    <mat-form-field appearance="outline" class="w-full">
                      <input matInput placeholder="https://instagram.com/abc" />
                    </mat-form-field>
                  </div>
                </div>
              </div>
              <div class="col-span-12 lg:col-span-6">
                <div class="grid grid-cols-12 sm:gap-6">
                  <div class="col-span-12 sm:col-span-3 flex items-center">
                    <mat-label class="text-sm font-semibold block mb-2"
                      >Quora
                    </mat-label>
                  </div>
                  <div class="col-span-12 sm:col-span-9">
                    <mat-form-field appearance="outline" class="w-full">
                      <input matInput placeholder="https://quora.com/abc" />
                    </mat-form-field>
                  </div>
                </div>
              </div>
            </div>
            <div class="mt-3 text-right rtl:text-left">
              <button mat-flat-button>Submit</button>
              <button mat-flat-button class="bg-error text-white! ms-2">
                Cancel
              </button>
            </div>
          </mat-card-content>
        </mat-tab>
      </mat-tab-group>
    </mat-card>
`;var Xn=(()=>{class O{constructor(){this.hide=true,this.hide2=true,this.conhide=true,this.alignhide=true,this.step=0,this.panelOpenState=false,this.codeForBasicLayout=Gn,this.codeForBasicLayoutTs=Hn,this.codeForBasicwithIcons=jn,this.codeForBasicwithIconsTs=Yn,this.codeForFormSeparator=Vn,this.codeForFormSeparatorTs=Ci,this.codeForFormLabelAlign=Wn,this.codeForFormLabelAlignTs=Ci,this.codeForCollpaseForm=Zn,this.codeForCollpaseFormTs=Ii,this.codeForFormwithTabs=Kn,this.codeForFormwithTabsTs=Ii;}setStep(E){this.step=E;}nextStep(){this.step++;}prevStep(){this.step--;}static{this.\u0275fac=function(U){return new(U||O)};}static{this.\u0275cmp=$_({type:O,selectors:[["app-form-horizontal"]],features:[qN([Sl()])],decls:622,vars:41,consts:[["birthpicker",""],["birthpicker2",""],["birthpicker3",""],[1,"grid","grid-cols-12","gap-6"],[1,"col-span-12","lg:col-span-6"],[3,"isTitle"],["Ctitle",""],["output",""],[1,"grid","grid-cols-12","sm:gap-6"],[1,"col-span-12","sm:col-span-4","flex","items-center"],[1,"text-sm","font-semibold","block","mb-2"],[1,"col-span-12","sm:col-span-8"],["appearance","outline",1,"w-full"],["matInput","","placeholder","John Deo"],["matInput","","placeholder","ACME Inc."],["matInput","","placeholder","john.deo","type","email"],["matTextSuffix",""],["matInput","","placeholder","123 4561 123"],["rows","5","matInput","","placeholder","Hi, Do you have a moment to talk Deo ?"],[1,"grid","grid-cols-12","sm:gap-6","justify-end"],["mat-flat-button",""],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["matPrefix","",1,"opacity-50"],["name","user",1,"size-5!","flex"],["name","building-arch",1,"size-5!","flex"],["name","mail",1,"size-5!","flex"],["name","phone",1,"size-5!","flex"],["name","message-2",1,"size-5!","flex"],[1,"mb-0!"],[1,"text-base","font-semibold","mb-4"],["matInput","",3,"type"],["mat-icon-button","","matSuffix","",3,"click"],[1,"opacity-50"],[1,"border-t","border-border"],["value","0"],["value","1"],["value","2"],["value","3"],["matInput","",3,"matDatepicker"],["matIconSuffix","",3,"for"],["matInput","","placeholder","123 4567 123"],["mat-flat-button","",1,"bg-error","text-white!","ms-2"],[1,"text-base","m-0","font-semibold","mb-4"],[1,"col-span-12","sm:col-span-4","flex","items-center","justify-end"],[1,"mat-headline-6","my-6"],["hideToggle","",1,"cardWithShadow",3,"opened","closed","expanded"],[1,"font-semibold","text-base"],[1,"col-span-12","lg:col-span-6","sm:col-span-6"],["matInput","","placeholder","150 Foot Ring Road"],["matInput","","placeholder","Jackson"],["aria-label","Select an option",1,"mt-2"],["value","1","color","primary"],["value","2","color","primary"],["matInput","","placeholder","123 4561 213"],["matInput","","placeholder","630012"],["matInput","","placeholder","Nr. wall street"],["mat-flat-button","",3,"click"],["value","3","color","primary"],["mat-flat-button","",1,"bg-error","text-white!",3,"click"],[1,"grid","grid-cols-12","gap-6","mt-3"],[1,"col-span-12","sm:col-span-9"],[1,"text-sm","font-semibold","mb-2","block"],["appearance","outline","color","primary",1,"w-full"],["matInput","","type","text","placeholder","123 200 540 620"],[1,"col-span-12","sm:col-span-6"],["matInput","","type","text","placeholder","John Deo"],[1,"col-span-12","sm:col-span-3"],["matInput","","type","text","placeholder","MM/YY"],["matInput","","type","text","placeholder","2501"],["matSuffix","",1,"opacity-50"],["name","info-square-rounded",1,"size-5!","flex"],[1,"cardWithShadow","mb-0!"],["mat-stretch-tabs","false","mat-align-tabs","start","animationDuration","0ms"],["label","Personal Info"],[1,"col-span-12","sm:col-span-3","flex","items-center"],["matInput","","placeholder","John"],["value","in"],["value","fr"],["value","af"],["matInput","","placeholder","Deo"],["value","en"],["matInput","","placeholder","123 4560 123"],[1,"mt-3","text-right","rtl:text-left"],["label","Account Details"],["matInput","","placeholder","John.Deo"],["matInput","","placeholder","john.deo"],["label","Social Links"],["matInput","","placeholder","https://twitter.com/abc"],["matInput","","placeholder","https://facebook.com/abc"],["matInput","","placeholder","https://plus.google.com/abc"],["matInput","","placeholder","https://linkedin.com/abc"],["matInput","","placeholder","https://instagram.com/abc"],["matInput","","placeholder","https://quora.com/abc"]],template:function(U,r){if(U&1&&(ya(0,"div",3)(1,"div",4)(2,"app-code-view",5)(3,"h4",6),FN(4,"Basic Layout"),nf(),ya(5,"div",7)(6,"form")(7,"div",8)(8,"div",9)(9,"mat-label",10),FN(10,"Name"),nf()(),ya(11,"div",11)(12,"mat-form-field",12),cD(13,"input",13),nf()()(),ya(14,"div",8)(15,"div",9)(16,"mat-label",10),FN(17,"Company"),nf()(),ya(18,"div",11)(19,"mat-form-field",12),cD(20,"input",14),nf()()(),ya(21,"div",8)(22,"div",9)(23,"mat-label",10),FN(24,"Email"),nf()(),ya(25,"div",11)(26,"mat-form-field",12),cD(27,"input",15),ya(28,"span",16),FN(29,"@exmaple.com"),nf()()()(),ya(30,"div",8)(31,"div",9)(32,"mat-label",10),FN(33,"Phone No"),nf()(),ya(34,"div",11)(35,"mat-form-field",12),cD(36,"input",17),nf()()(),ya(37,"div",8)(38,"div",9)(39,"mat-label",10),FN(40,"Message "),nf()(),ya(41,"div",11)(42,"mat-form-field",12),cD(43,"textarea",18),nf()()(),ya(44,"div",19)(45,"div",11)(46,"button",20),FN(47,"Send"),nf()()()()(),ya(48,"div",21)(49,"pre"),FN(50,"          "),cD(51,"code",22),FN(52,`
        `),nf()(),ya(53,"div",23)(54,"pre"),FN(55,"          "),cD(56,"code",24),FN(57,`
        `),nf()()()(),ya(58,"div",4)(59,"app-code-view",5)(60,"h4",6),FN(61,"Basic with Icons"),nf(),ya(62,"div",7)(63,"form")(64,"div",8)(65,"div",9)(66,"mat-label",10),FN(67,"Name"),nf()(),ya(68,"div",11)(69,"mat-form-field",12),cD(70,"input",13),ya(71,"mat-icon",25),cD(72,"i-tabler",26),nf()()()(),ya(73,"div",8)(74,"div",9)(75,"mat-label",10),FN(76,"Company"),nf()(),ya(77,"div",11)(78,"mat-form-field",12),cD(79,"input",14),ya(80,"mat-icon",25),cD(81,"i-tabler",27),nf()()()(),ya(82,"div",8)(83,"div",9)(84,"mat-label",10),FN(85,"Email"),nf()(),ya(86,"div",11)(87,"mat-form-field",12),cD(88,"input",15),ya(89,"mat-icon",25),cD(90,"i-tabler",28),nf()()()(),ya(91,"div",8)(92,"div",9)(93,"mat-label",10),FN(94,"Phone No"),nf()(),ya(95,"div",11)(96,"mat-form-field",12),cD(97,"input",17),ya(98,"mat-icon",25),cD(99,"i-tabler",29),nf()()()(),ya(100,"div",8)(101,"div",9)(102,"mat-label",10),FN(103,"Message "),nf()(),ya(104,"div",11)(105,"mat-form-field",12),cD(106,"textarea",18),ya(107,"mat-icon",25),cD(108,"i-tabler",30),nf()()()(),ya(109,"div",19)(110,"div",11)(111,"button",20),FN(112,"Send"),nf()()()()(),ya(113,"div",21)(114,"pre"),FN(115,"          "),cD(116,"code",22),FN(117,`
        `),nf()(),ya(118,"div",23)(119,"pre"),FN(120,"          "),cD(121,"code",24),FN(122,`
        `),nf()()()(),ya(123,"div",4)(124,"app-code-view",5)(125,"h4",6),FN(126,"Form Separator"),nf(),ya(127,"div",7)(128,"mat-card",31)(129,"mat-card-content")(130,"h4",32),FN(131,"Account Details"),nf(),ya(132,"div",8)(133,"div",9)(134,"mat-label",10),FN(135,"Username "),nf()(),ya(136,"div",11)(137,"mat-form-field",12),cD(138,"input",13),nf()()(),ya(139,"div",8)(140,"div",9)(141,"mat-label",10),FN(142,"Email"),nf()(),ya(143,"div",11)(144,"mat-form-field",12),cD(145,"input",15),ya(146,"span",16),FN(147,"@exmaple.com"),nf()()()(),ya(148,"div",8)(149,"div",9)(150,"mat-label",10),FN(151,"Password "),nf()(),ya(152,"div",11)(153,"mat-form-field",12),cD(154,"input",33),ya(155,"button",34),mD("click",function(){return r.hide=!r.hide}),ya(156,"mat-icon",35),FN(157),nf()()()()()(),ya(158,"mat-card-content",36)(159,"h4",32),FN(160,"Personal Info"),nf(),ya(161,"div",8)(162,"div",9)(163,"mat-label",10),FN(164,"Full Name "),nf()(),ya(165,"div",11)(166,"mat-form-field",12),cD(167,"input",13),nf()()(),ya(168,"div",8)(169,"div",9)(170,"mat-label",10),FN(171,"Country "),nf()(),ya(172,"div",11)(173,"mat-form-field",12)(174,"mat-select",37),cD(175,"mat-option",37),ya(176,"mat-option",38),FN(177,"India"),nf(),ya(178,"mat-option",39),FN(179,"Africa"),nf(),ya(180,"mat-option",40),FN(181,"United Kingdom"),nf()()()()(),ya(182,"div",8)(183,"div",9)(184,"mat-label",10),FN(185,"Birth Date "),nf()(),ya(186,"div",11)(187,"mat-form-field",12),cD(188,"input",41)(189,"mat-datepicker-toggle",42)(190,"mat-datepicker",null,0),nf()()(),ya(192,"div",8)(193,"div",9)(194,"mat-label",10),FN(195,"Phone no "),nf()(),ya(196,"div",11)(197,"mat-form-field",12),cD(198,"input",43),nf()()(),ya(199,"div",19)(200,"div",11)(201,"button",20),FN(202,"Submit"),nf(),ya(203,"button",44),FN(204," Cancel "),nf()()()()()(),ya(205,"div",21)(206,"pre"),FN(207,"          "),cD(208,"code",22),FN(209,`
        `),nf()(),ya(210,"div",23)(211,"pre"),FN(212,"          "),cD(213,"code",24),FN(214,`
        `),nf()()()(),ya(215,"div",4)(216,"app-code-view",5)(217,"h4",6),FN(218,"Form Label Alignment"),nf(),ya(219,"div",7)(220,"mat-card",31)(221,"mat-card-content")(222,"h4",45),FN(223,"Account Details"),nf(),ya(224,"div",8)(225,"div",46)(226,"mat-label",10),FN(227,"Username "),nf()(),ya(228,"div",11)(229,"mat-form-field",12),cD(230,"input",13),nf()()(),ya(231,"div",8)(232,"div",46)(233,"mat-label",10),FN(234,"Email"),nf()(),ya(235,"div",11)(236,"mat-form-field",12),cD(237,"input",15),ya(238,"span",16),FN(239,"@exmaple.com"),nf()()()(),ya(240,"div",8)(241,"div",46)(242,"mat-label",10),FN(243,"Password "),nf()(),ya(244,"div",11)(245,"mat-form-field",12),cD(246,"input",33),ya(247,"button",34),mD("click",function(){return r.alignhide=!r.alignhide}),ya(248,"mat-icon",35),FN(249),nf()()()()()(),ya(250,"mat-card-content",36)(251,"h4",45),FN(252,"Personal Info"),nf(),ya(253,"div",8)(254,"div",46)(255,"mat-label",10),FN(256,"Full Name "),nf()(),ya(257,"div",11)(258,"mat-form-field",12),cD(259,"input",13),nf()()(),ya(260,"div",8)(261,"div",46)(262,"mat-label",10),FN(263,"Country "),nf()(),ya(264,"div",11)(265,"mat-form-field",12)(266,"mat-select",37),cD(267,"mat-option",37),ya(268,"mat-option",38),FN(269,"India"),nf(),ya(270,"mat-option",39),FN(271,"Africa"),nf(),ya(272,"mat-option",40),FN(273,"United Kingdom"),nf()()()()(),ya(274,"div",8)(275,"div",46)(276,"mat-label",10),FN(277,"Birth Date "),nf()(),ya(278,"div",11)(279,"mat-form-field",12),cD(280,"input",41)(281,"mat-datepicker-toggle",42)(282,"mat-datepicker",null,1),nf()()(),ya(284,"div",8)(285,"div",46)(286,"mat-label",10),FN(287,"Phone no "),nf()(),ya(288,"div",11)(289,"mat-form-field",12),cD(290,"input",43),nf()()(),ya(291,"div",19)(292,"div",11)(293,"button",20),FN(294,"Submit"),nf(),ya(295,"button",44),FN(296," Cancel "),nf()()()()()(),ya(297,"div",21)(298,"pre"),FN(299,"          "),cD(300,"code",22),FN(301,`
        `),nf()(),ya(302,"div",23)(303,"pre"),FN(304,"          "),cD(305,"code",24),FN(306,`
        `),nf()()()()(),ya(307,"h4",47),FN(308,"Collapsible Section"),nf(),ya(309,"app-code-view")(310,"div",7)(311,"mat-accordion")(312,"mat-expansion-panel",48),mD("opened",function(){return r.panelOpenState=true})("closed",function(){return r.panelOpenState=false}),ya(313,"mat-expansion-panel-header")(314,"mat-panel-title",49),FN(315,"Delivery Address "),nf()(),ya(316,"div",3)(317,"div",50)(318,"div",8)(319,"div",46)(320,"mat-label",10),FN(321,"Full Name "),nf()(),ya(322,"div",11)(323,"mat-form-field",12),cD(324,"input",13),nf()()(),ya(325,"div",8)(326,"div",46)(327,"mat-label",10),FN(328,"Address "),nf()(),ya(329,"div",11)(330,"mat-form-field",12),cD(331,"input",51),nf()()(),ya(332,"div",8)(333,"div",46)(334,"mat-label",10),FN(335,"City "),nf()(),ya(336,"div",11)(337,"mat-form-field",12),cD(338,"input",52),nf()()(),ya(339,"div",8)(340,"div",46)(341,"mat-label",10),FN(342,"Address Type "),nf()(),ya(343,"div",11)(344,"mat-radio-group",53)(345,"mat-radio-button",54),FN(346,"Home (All day delivery)"),nf(),ya(347,"mat-radio-button",55),FN(348,"Office (Delivery between 10 AM - 5 PM)"),nf()()()()(),ya(349,"div",50)(350,"div",8)(351,"div",46)(352,"mat-label",10),FN(353,"Phone "),nf()(),ya(354,"div",11)(355,"mat-form-field",12),cD(356,"input",56),nf()()(),ya(357,"div",8)(358,"div",46)(359,"mat-label",10),FN(360,"Pincode "),nf()(),ya(361,"div",11)(362,"mat-form-field",12),cD(363,"input",57),nf()()(),ya(364,"div",8)(365,"div",46)(366,"mat-label",10),FN(367,"Landmark "),nf()(),ya(368,"div",11)(369,"mat-form-field",12),cD(370,"input",58),nf()()()()(),ya(371,"mat-action-row")(372,"button",59),mD("click",function(){return r.nextStep()}),FN(373,"Next"),nf()()(),ya(374,"mat-expansion-panel",48),mD("opened",function(){return r.panelOpenState=true})("closed",function(){return r.panelOpenState=false}),ya(375,"mat-expansion-panel-header")(376,"mat-panel-title",49),FN(377,"Delivery Options "),nf()(),ya(378,"mat-radio-group",53)(379,"mat-radio-button",54),FN(380,"Standard 3-5 Days"),nf(),ya(381,"mat-radio-button",55),FN(382,"Express"),nf(),ya(383,"mat-radio-button",60),FN(384,"Overnight"),nf()(),ya(385,"mat-action-row")(386,"button",61),mD("click",function(){return r.prevStep()}),FN(387," Previous "),nf(),ya(388,"button",59),mD("click",function(){return r.nextStep()}),FN(389,"Next"),nf()()(),ya(390,"mat-expansion-panel",48),mD("opened",function(){return r.panelOpenState=true})("closed",function(){return r.panelOpenState=false}),ya(391,"mat-expansion-panel-header")(392,"mat-panel-title",49),FN(393,"Payment Method "),nf()(),ya(394,"mat-radio-group",53)(395,"mat-radio-button",54),FN(396,"Credit/Debit/ATM Card "),nf(),ya(397,"mat-radio-button",55),FN(398,"Cash on Delivery"),nf()(),ya(399,"div",62)(400,"div",63)(401,"mat-label",64),FN(402,"Card Number"),nf(),ya(403,"mat-form-field",65),cD(404,"input",66),nf(),ya(405,"div",62)(406,"div",67)(407,"mat-label",64),FN(408,"Name"),nf(),ya(409,"mat-form-field",12),cD(410,"input",68),nf()(),ya(411,"div",69)(412,"mat-label",64),FN(413,"Exp. Date"),nf(),ya(414,"mat-form-field",12),cD(415,"input",70),nf()(),ya(416,"div",69)(417,"mat-label",64),FN(418,"CCV Code"),nf(),ya(419,"mat-form-field",12),cD(420,"input",71),ya(421,"mat-icon",72),cD(422,"i-tabler",73),nf()()()()()(),ya(423,"mat-action-row")(424,"button",61),mD("click",function(){return r.prevStep()}),FN(425," Previous "),nf(),ya(426,"button",59),mD("click",function(){return r.nextStep()}),FN(427,"End"),nf()()()()(),ya(428,"div",21)(429,"pre"),FN(430,"      "),cD(431,"code",22),FN(432,`
    `),nf()(),ya(433,"div",23)(434,"pre"),FN(435,"      "),cD(436,"code",24),FN(437,`
    `),nf()()(),ya(438,"h4",47),FN(439,"Form with Tabs"),nf(),ya(440,"app-code-view")(441,"div",7)(442,"mat-card",74)(443,"mat-tab-group",75)(444,"mat-tab",76)(445,"mat-card-content")(446,"div",3)(447,"div",4)(448,"div",8)(449,"div",77)(450,"mat-label",10),FN(451,"First Name "),nf()(),ya(452,"div",63)(453,"mat-form-field",12),cD(454,"input",78),nf()()(),ya(455,"div",8)(456,"div",77)(457,"mat-label",10),FN(458,"Country "),nf()(),ya(459,"div",63)(460,"mat-form-field",12)(461,"mat-select",38),cD(462,"mat-option",38),ya(463,"mat-option",79),FN(464,"India"),nf(),ya(465,"mat-option",80),FN(466,"France"),nf(),ya(467,"mat-option",81),FN(468,"Africa"),nf()()()()(),ya(469,"div",8)(470,"div",77)(471,"mat-label",10),FN(472,"Birth Date "),nf()(),ya(473,"div",63)(474,"mat-form-field",12),cD(475,"input",41)(476,"mat-datepicker-toggle",42)(477,"mat-datepicker",null,2),nf()()()(),ya(479,"div",4)(480,"div",8)(481,"div",77)(482,"mat-label",10),FN(483,"Last Name "),nf()(),ya(484,"div",63)(485,"mat-form-field",12),cD(486,"input",82),nf()()(),ya(487,"div",8)(488,"div",77)(489,"mat-label",10),FN(490,"Language "),nf()(),ya(491,"div",63)(492,"mat-form-field",12)(493,"mat-select",83)(494,"mat-option",83),FN(495,"English"),nf(),ya(496,"mat-option",80),FN(497,"French"),nf()()()()(),ya(498,"div",8)(499,"div",77)(500,"mat-label",10),FN(501,"Phone no "),nf()(),ya(502,"div",63)(503,"mat-form-field",12),cD(504,"input",84),nf()()()()(),ya(505,"div",85)(506,"button",20),FN(507,"Submit"),nf(),ya(508,"button",44),FN(509," Cancel "),nf()()()(),ya(510,"mat-tab",86)(511,"mat-card-content")(512,"div",3)(513,"div",4)(514,"div",8)(515,"div",77)(516,"mat-label",10),FN(517,"Username "),nf()(),ya(518,"div",63)(519,"mat-form-field",12),cD(520,"input",87),nf()()(),ya(521,"div",8)(522,"div",77)(523,"mat-label",10),FN(524,"Password "),nf()(),ya(525,"div",63)(526,"mat-form-field",12),cD(527,"input",33),ya(528,"button",34),mD("click",function(){return r.hide2=!r.hide2}),ya(529,"mat-icon",35),FN(530),nf()()()()()(),ya(531,"div",4)(532,"div",8)(533,"div",77)(534,"mat-label",10),FN(535,"Email "),nf()(),ya(536,"div",63)(537,"mat-form-field",12),cD(538,"input",88),ya(539,"span",16),FN(540,"@exmaple.com"),nf()()()(),ya(541,"div",8)(542,"div",77)(543,"mat-label",10),FN(544,"Confirm "),nf()(),ya(545,"div",63)(546,"mat-form-field",12),cD(547,"input",33),ya(548,"button",34),mD("click",function(){return r.conhide=!r.conhide}),ya(549,"mat-icon",35),FN(550),nf()()()()()()(),ya(551,"div",85)(552,"button",20),FN(553,"Submit"),nf(),ya(554,"button",44),FN(555," Cancel "),nf()()()(),ya(556,"mat-tab",89)(557,"mat-card-content")(558,"div",3)(559,"div",4)(560,"div",8)(561,"div",77)(562,"mat-label",10),FN(563,"Twitter "),nf()(),ya(564,"div",63)(565,"mat-form-field",12),cD(566,"input",90),nf()()()(),ya(567,"div",4)(568,"div",8)(569,"div",77)(570,"mat-label",10),FN(571,"Facebook "),nf()(),ya(572,"div",63)(573,"mat-form-field",12),cD(574,"input",91),nf()()()(),ya(575,"div",4)(576,"div",8)(577,"div",77)(578,"mat-label",10),FN(579,"Google "),nf()(),ya(580,"div",63)(581,"mat-form-field",12),cD(582,"input",92),nf()()()(),ya(583,"div",4)(584,"div",8)(585,"div",77)(586,"mat-label",10),FN(587,"Linkedin "),nf()(),ya(588,"div",63)(589,"mat-form-field",12),cD(590,"input",93),nf()()()(),ya(591,"div",4)(592,"div",8)(593,"div",77)(594,"mat-label",10),FN(595,"Instagram "),nf()(),ya(596,"div",63)(597,"mat-form-field",12),cD(598,"input",94),nf()()()(),ya(599,"div",4)(600,"div",8)(601,"div",77)(602,"mat-label",10),FN(603,"Quora "),nf()(),ya(604,"div",63)(605,"mat-form-field",12),cD(606,"input",95),nf()()()()(),ya(607,"div",85)(608,"button",20),FN(609,"Submit"),nf(),ya(610,"button",44),FN(611," Cancel "),nf()()()()()()(),ya(612,"div",21)(613,"pre"),FN(614,"      "),cD(615,"code",22),FN(616,`
    `),nf()(),ya(617,"div",23)(618,"pre"),FN(619,"      "),cD(620,"code",24),FN(621,`
    `),nf()()()),U&2){let v=dN(191),a=dN(283),o=dN(478);sS(2),aD("isTitle",true),sS(49),aD("highlight",r.codeForBasicLayout),sS(5),aD("highlightAuto",r.codeForBasicLayoutTs),sS(3),aD("isTitle",true),sS(57),aD("highlight",r.codeForBasicwithIcons),sS(5),aD("highlightAuto",r.codeForBasicwithIconsTs),sS(3),aD("isTitle",true),sS(30),aD("type",r.hide?"password":"text"),sS(),sD("aria-label","Hide password")("aria-pressed",r.hide),sS(2),VD(r.hide?"visibility_off":"visibility"),sS(31),aD("matDatepicker",v),sS(),aD("for",v),sS(19),aD("highlight",r.codeForFormSeparator),sS(5),aD("highlightAuto",r.codeForFormSeparatorTs),sS(3),aD("isTitle",true),sS(30),aD("type",r.alignhide?"password":"text"),sS(),sD("aria-label","Hide password")("aria-pressed",r.alignhide),sS(2),VD(r.alignhide?"visibility_off":"visibility"),sS(31),aD("matDatepicker",a),sS(),aD("for",a),sS(19),aD("highlight",r.codeForFormLabelAlign),sS(5),aD("highlightAuto",r.codeForFormLabelAlignTs),sS(7),aD("expanded",r.step===0),sS(62),aD("expanded",r.step===1),sS(16),aD("expanded",r.step===2),sS(41),aD("highlight",r.codeForCollpaseForm),sS(5),aD("highlightAuto",r.codeForCollpaseFormTs),sS(39),aD("matDatepicker",o),sS(),aD("for",o),sS(51),aD("type",r.hide2?"password":"text"),sS(),sD("aria-label","Hide password")("aria-pressed",r.hide2),sS(2),VD(r.hide2?"visibility_off":"visibility"),sS(17),aD("type",r.hide?"password":"text"),sS(),sD("aria-label","Hide password")("aria-pressed",r.conhide),sS(2),VD(r.conhide?"visibility_off":"visibility"),sS(65),aD("highlight",r.codeForFormwithTabs),sS(5),aD("highlightAuto",r.codeForFormwithTabsTs);}},dependencies:[Eg,An$1,Ld,La,go$1,Oa,tr,gd,_d,Jp,Mo$1,ja$1,fb,Eb,Db,Vn$1,zt,zn$1,Kt,Hn$1,wn$1,Xa,Kf,Ad,ka,S,$t,eg,Na,ya$1,_,oe,he,le],encapsulation:2});}}return O})();function Qn(O$1){O$1||(O$1=g(Ke));let ge=new O(E=>{if(O$1.destroyed){E.next();return}return O$1.onDestroy(E.next.bind(E))});return E=>E.pipe(th(ge))}var Jn=`  import { Component } from '@angular/core';
import { MaterialModule } from '../../../material.module';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatCheckboxModule } from '@angular/material/checkbox';


@Component({
  selector: 'app-form-layouts',
  imports: [
    MaterialModule,
    MatFormFieldModule,
    MatInputModule,
    MatCheckboxModule,
  ],
  templateUrl: './form-layouts.component.html',
})
export class AppFormLayoutsComponent {
  constructor() {}
 
}

`,qn=`  import {ChangeDetectionStrategy, Component, signal} from '@angular/core';
import {takeUntilDestroyed} from '@angular/core/rxjs-interop';
import {FormControl, FormsModule, ReactiveFormsModule, Validators} from '@angular/forms';
import {MatFormFieldModule} from '@angular/material/form-field';
import {MatInputModule} from '@angular/material/input';
import {merge} from 'rxjs';

/** @title Form field with error messages */
@Component({
  selector: 'form-layout',
  templateUrl: 'form-layout.html',
  styleUrl: 'form-layout.css',
  imports: [MatFormFieldModule, MatInputModule, FormsModule, ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AppFormLayoutComponent {
  readonly email = new FormControl('', [Validators.required, Validators.email]);

  errorMessage = signal('');

  constructor() {
    merge(this.email.statusChanges, this.email.valueChanges)
      .pipe(takeUntilDestroyed())
      .subscribe(() => this.updateErrorMessage());
  }

  updateErrorMessage() {
    if (this.email.hasError('required')) {
      this.errorMessage.set('You must enter a value');
    } else if (this.email.hasError('email')) {
      this.errorMessage.set('Not a valid email');
    } else {
      this.errorMessage.set('');
    }
  }
}

`,eo=`  import { Component } from '@angular/core';
import { MaterialModule } from '../../../material.module';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatRadioModule } from '@angular/material/radio';
import { MatCheckboxModule } from '@angular/material/checkbox';


@Component({
  selector: 'app-form-layouts',
  imports: [
    MaterialModule,
    MatFormFieldModule,
    MatInputModule,
    MatCheckboxModule, 
    MatRadioModule
  ],
  templateUrl: './form-layouts.component.html',
})
export class AppFormLayoutsComponent {
  constructor() {}

   foods: Food[] = [
    { value: 'steak-0', viewValue: 'One' },
    { value: 'pizza-1', viewValue: 'Two' },
    { value: 'tacos-2', viewValue: 'Three' },
    { value: 'tacos-3', viewValue: 'Four' },
  ];

  selectedFood = this.foods[2].value;
 
}

`,to=`  import { Component } from '@angular/core';
import { MaterialModule } from '../../../material.module';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatRadioModule } from '@angular/material/radio';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { provideNativeDateAdapter } from '@angular/material/core';


@Component({
  selector: 'app-form-layouts',
  imports: [
    MaterialModule,
    MatFormFieldModule,
    MatInputModule,
    MatCheckboxModule, 
    MatRadioModule, MatDatepickerModule
  ],
  templateUrl: './form-layouts.component.html',
  providers: [provideNativeDateAdapter()],
})
export class AppFormLayoutsComponent {
  constructor() {}

   foods: Food[] = [
    { value: 'steak-0', viewValue: 'One' },
    { value: 'pizza-1', viewValue: 'Two' },
    { value: 'tacos-2', viewValue: 'Three' },
    { value: 'tacos-3', viewValue: 'Four' },
  ];

  selectedFood = this.foods[2].value;
 
}

`,ao=`  import { Component } from '@angular/core';
import { MaterialModule } from '../../../material.module';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatCheckboxModule } from '@angular/material/checkbox';


@Component({
  selector: 'app-form-layouts',
  imports: [
    MaterialModule,
    MatFormFieldModule,
    MatInputModule,
    MatCheckboxModule,
  ],
  templateUrl: './form-layouts.component.html',
})
export class AppFormLayoutsComponent {
  constructor() {}
 
}

`,io=`  import { Component } from '@angular/core';
import { MaterialModule } from '../../../material.module';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { TablerIconComponent } from 'angular-tabler-icons';

@Component({
  selector: 'app-form-layouts',
  imports: [
    MaterialModule,
    MatFormFieldModule,
    MatInputModule,
    MatCheckboxModule,
    TablerIconComponent
  ],
  templateUrl: './form-layouts.component.html',
})
export class AppFormLayoutsComponent {
  constructor() {}
 
}

`,ro=`  import { Component } from '@angular/core';
import { MaterialModule } from '../../../material.module';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { TablerIconComponent } from 'angular-tabler-icons';

@Component({
  selector: 'app-form-layouts',
  imports: [
    MaterialModule,
    MatFormFieldModule,
    MatInputModule,
    MatCheckboxModule,
    TablerIconComponent
  ],
  templateUrl: './form-layouts.component.html',
})
export class AppFormLayoutsComponent {
  constructor() {}
 
}

`;var no=`    <form>
        <!-- input -->
        <mat-label class="text-sm font-semibold mb-2 block">Email</mat-label>
        <mat-form-field appearance="outline" class="w-full" color="primary">
            <input matInput />
            <mat-hint> We'll never share your email with anyone else.</mat-hint>
        </mat-form-field>
        <!-- input -->
        <mat-label class="text-sm font-semibold mb-2 block mt-3"
            >Password</mat-label>
        <mat-form-field appearance="outline" class="w-full" color="primary">
            <input matInput type="password" />
        </mat-form-field>
        <!-- input -->
        <mat-checkbox color="primary">Check Me Out!</mat-checkbox>
        <div class="mt-3">
            <button mat-flat-button color="primary">Submit</button>
        </div>
    </form>
`,oo=`    <form>
        <mat-label class="text-sm font-semibold mb-2 block">Error</mat-label>
        <mat-form-field appearance="outline" class="w-full">
            <input
            matInput
            placeholder="pat@example.com"
            [formControl]="email"
            (blur)="updateErrorMessage()"
            required
            />

            @if (email.invalid) {
            <mat-error>{{ errorMessage() }}</mat-error>
            }
        </mat-form-field>
    </form>
`,lo=`    <form>
      <!-- input -->
      <mat-label class="text-sm font-semibold mb-2 block">Default Text</mat-label>
      <mat-form-field appearance="outline" class="w-full" color="primary">
        <input matInput value="George deo" />
      </mat-form-field>

      <!-- input -->
      <mat-label class="text-sm font-semibold mb-2 block">Email</mat-label>
      <mat-form-field appearance="outline" class="w-full" color="primary">
        <input matInput type="email" />
      </mat-form-field>

      <!-- input -->
      <mat-label class="text-sm font-semibold mb-2 block">Password</mat-label>
      <mat-form-field appearance="outline" class="w-full" color="primary">
        <input matInput type="password" />
      </mat-form-field>

      <!-- input -->
      <mat-label class="text-sm font-semibold mb-2 block">Textarea</mat-label>
      <mat-form-field appearance="outline" class="w-full" color="primary">
        <textarea matInput rows="5"></textarea>
      </mat-form-field>

      <div class="grid grid-cols-12 gap-6">
        <!-- checkbox -->
        <div class="col-span-12 sm:col-span-6 lg:col-span-4">
          <mat-checkbox color="primary"
            >Check this custom checkbox</mat-checkbox
          >
          <mat-checkbox color="primary"
            >Check this custom checkbox</mat-checkbox
          >
          <mat-checkbox color="primary"
            >Check this custom checkbox</mat-checkbox
          >
        </div>
        <!-- radio -->
        <div class="col-span-12 sm:col-span-6 lg:col-span-4">
          <mat-radio-group aria-label="Select an option">
            <mat-radio-button color="primary" value="1"
              >Toggle this custom radio</mat-radio-button
            >
            <mat-radio-button color="primary" value="2"
              >Toggle this custom radio</mat-radio-button
            >
            <mat-radio-button color="primary" value="3"
              >Toggle this custom radio</mat-radio-button
            >
          </mat-radio-group>
        </div>
      </div>
      <mat-label class="text-sm font-semibold mb-2 block mt-3">Select</mat-label>
      <mat-form-field appearance="outline" class="w-full">
        <mat-select [(value)]="selectedFood">
          @for(option of foods; track option.value) {
          <mat-option [value]="option.value">{{ option.viewValue }}</mat-option>
          }
        </mat-select>
      </mat-form-field>

      <div class="mt-3">
        <button mat-flat-button color="primary">Submit</button>
      </div>
    </form>
`,so=`    <div class="p-4 bg-light-primary rounded-md">
      <h5 class="text-sm text-primary flex items-center font-semibold">
        <i-tabler name="info-circle" class="size-5! me-2 flex"></i-tabler
        >Person Info
      </h5>
    </div>

    <div class="grid grid-cols-12 gap-6 mt-5">
      <div class="col-span-12 lg:col-span-6">
        <!-- input -->
        <mat-label class="text-sm font-semibold mb-2 block">First Name</mat-label>
        <mat-form-field appearance="outline" class="w-full" color="primary">
          <input matInput type="text" />
        </mat-form-field>

        <!-- input -->
        <mat-label class="text-sm font-semibold mb-2 block"
          >Select Gender</mat-label
        >
        <mat-form-field appearance="outline" class="w-full">
          <mat-select value="male">
            <mat-option value="male">Male</mat-option>
            <mat-option value="female">Female</mat-option>
            <mat-option value="other">Other</mat-option>
          </mat-select>
        </mat-form-field>

        <!-- input -->
        <mat-label class="text-sm font-semibold mb-2 block">Membership</mat-label>
        <mat-radio-group aria-label="Select an option">
          <mat-radio-button value="1" color="primary">Free</mat-radio-button>
          <mat-radio-button value="2" color="primary">Paid</mat-radio-button>
        </mat-radio-group>
      </div>
      <div class="col-span-12 lg:col-span-6">
        <!-- input -->
        <mat-label class="text-sm font-semibold mb-2 block">Last Name</mat-label>
        <mat-form-field appearance="outline" class="w-full" color="primary">
          <input matInput type="text" />
        </mat-form-field>

        <!-- input -->
        <mat-label class="text-sm font-semibold mb-2 block"
          >Date of Birth</mat-label
        >
        <mat-form-field appearance="outline" class="w-full">
          <input matInput [matDatepicker]="picker" />
          <mat-datepicker-toggle
            matIconSuffix
            [for]="picker"
          ></mat-datepicker-toggle>
          <mat-datepicker #picker></mat-datepicker>
        </mat-form-field>
      </div>
    </div>

    <div class="p-4 bg-light-primary rounded-md my-5">
      <h5 class="text-sm text-primary flex items-center font-semibold">
        <i-tabler name="info-circle" class="size-5! me-2 flex"></i-tabler
        >Address
      </h5>
    </div>

    <div class="grid grid-cols-12 gap-6 mt-5">
      <div class="col-span-12">
        <!-- input -->
        <mat-label class="text-sm font-semibold mb-2 block">Street</mat-label>
        <mat-form-field appearance="outline" class="w-full" color="primary">
          <input matInput type="text" />
        </mat-form-field>
      </div>

      <div class="col-span-12 lg:col-span-6">
        <!-- input -->
        <mat-label class="text-sm font-semibold mb-2 block">City</mat-label>
        <mat-form-field appearance="outline" class="w-full" color="primary">
          <input matInput type="text" />
        </mat-form-field>
      </div>

      <div class="col-span-12 lg:col-span-6">
        <!-- input -->
        <mat-label class="text-sm font-semibold mb-2 block">State</mat-label>
        <mat-form-field appearance="outline" class="w-full" color="primary">
          <input matInput type="text" />
        </mat-form-field>
      </div>

      <div class="col-span-12 lg:col-span-6">
        <!-- input -->
        <mat-label class="text-sm font-semibold mb-2 block">Post Code</mat-label>
        <mat-form-field appearance="outline" class="w-full" color="primary">
          <input matInput type="text" />
        </mat-form-field>
      </div>

      <div class="col-span-12 lg:col-span-6">
        <!-- input -->
        <mat-label class="text-sm font-semibold mb-2 block">Country</mat-label>
        <mat-form-field appearance="outline" class="w-full">
          <mat-select value="male">
            <mat-option value="india">India</mat-option>
            <mat-option value="uk">United Kingdom</mat-option>
            <mat-option value="africa">Africa</mat-option>
          </mat-select>
        </mat-form-field>
      </div>
    </div>

    <button mat-flat-button class="bg-error text-white!">Cancel</button>
    <button mat-flat-button class="ms-2">Submit</button>
`,mo=`   <form>
      <!-- input -->
      <mat-label class="text-sm font-semibold mb-2 block">Name</mat-label>
      <mat-form-field appearance="outline" class="w-full">
        <input matInput disabled />
      </mat-form-field>
      <!-- input -->
      <mat-label class="text-sm font-semibold mb-2 block">Email</mat-label>
      <mat-form-field appearance="outline" class="w-full">
        <input matInput disabled type="email" />
      </mat-form-field>
      <!-- input -->
      <mat-label class="text-sm font-semibold mb-2 block">Password</mat-label>
      <mat-form-field appearance="outline" class="w-full">
        <input matInput disabled type="password" />
      </mat-form-field>
      <button mat-raised-button disabled>Submit</button>
    </form>
`,co=`   <form>
          <!-- input -->
          <mat-label class="text-sm font-semibold mb-2 block">Username</mat-label>
          <mat-form-field appearance="outline" class="w-full">
            <input matInput placeholder="Username" />
            <mat-icon matPrefix>
              <i-tabler name="user" class="size-5! flex"></i-tabler>
            </mat-icon>
          </mat-form-field>

          <!-- input -->
          <mat-label class="text-sm font-semibold mb-2 block">Email</mat-label>
          <mat-form-field appearance="outline" class="w-full">
            <input matInput placeholder="Email" />
            <mat-icon matPrefix>
              <i-tabler name="mail" class="size-5! flex"></i-tabler>
            </mat-icon>
          </mat-form-field>

          <!-- input -->
          <mat-label class="text-sm font-semibold mb-2 block">Password</mat-label>
          <mat-form-field appearance="outline" class="w-full">
            <input matInput placeholder="Password" type="password" />
            <mat-icon matPrefix>
              <i-tabler name="lock" class="size-5! flex"></i-tabler>
            </mat-icon>
          </mat-form-field>

          <!-- input -->
          <mat-label class="text-sm font-semibold mb-2 block"
            >Confirm Password</mat-label
          >
          <mat-form-field appearance="outline" class="w-full">
            <input matInput placeholder="Confirm Password" type="password" />
            <mat-icon matPrefix>
              <i-tabler name="lock" class="size-5! flex"></i-tabler>
            </mat-icon>
          </mat-form-field>
          <!-- input -->
          <mat-checkbox color="primary">Remember Me!</mat-checkbox>
          <div class="flex items-center gap-2 mt-2 border-t border-border pt-5">
            <button mat-flat-button color="primary">Submit</button>
            <button mat-flat-button class="bg-error text-white!">Cancel</button>
          </div>
        </form>
`,po=`   <form>
          <!-- input -->
          <mat-label class="text-sm font-semibold mb-2 block">Username</mat-label>
          <mat-form-field appearance="outline" class="w-full">
            <input matInput placeholder="Username" />
            <mat-icon matSuffix>
              <i-tabler name="user" class="size-5! flex"></i-tabler>
            </mat-icon>
          </mat-form-field>

          <!-- input -->
          <mat-label class="text-sm font-semibold mb-2 block">Email</mat-label>
          <mat-form-field appearance="outline" class="w-full">
            <input matInput placeholder="Email" />
            <mat-icon matSuffix>
              <i-tabler name="mail" class="size-5! flex"></i-tabler>
            </mat-icon>
          </mat-form-field>

          <!-- input -->
          <mat-label class="text-sm font-semibold mb-2 block">Password</mat-label>
          <mat-form-field appearance="outline" class="w-full">
            <input matInput placeholder="Password" type="password" />
            <mat-icon matSuffix>
              <i-tabler name="lock" class="size-5! flex"></i-tabler>
            </mat-icon>
          </mat-form-field>

          <!-- input -->
          <mat-label class="text-sm font-semibold mb-2 block"
            >Confirm Password</mat-label
          >
          <mat-form-field appearance="outline" class="w-full">
            <input matInput placeholder="Confirm Password" type="password" />
            <mat-icon matSuffix>
              <i-tabler name="lock" class="size-5! flex"></i-tabler>
            </mat-icon>
          </mat-form-field>
          <!-- input -->
          <mat-checkbox color="primary">Remember Me!</mat-checkbox>

          <div
            class="flex items-center gap-2 mt-2 border-t border-border pt-5"
          >
            <button mat-flat-button color="primary">Submit</button>
            <button mat-flat-button class="bg-error text-white!">Cancel</button>
          </div>
        </form>
`;var Qo=(O,ge)=>ge.value;function Jo(O,ge){if(O&1&&(ya(0,"mat-error"),FN(1),nf()),O&2){let E=rN();sS(),VD(E.errorMessage());}}function qo(O,ge){if(O&1&&(ya(0,"mat-option",29),FN(1),nf()),O&2){let E=ge.$implicit;aD("value",E.value),sS(),VD(E.viewValue);}}var uo=(()=>{class O{constructor(){this.email=new ht("",[$e.required,$e.email]),this.errorMessage=Po$1(""),this.foods=[{value:"steak-0",viewValue:"One"},{value:"pizza-1",viewValue:"Two"},{value:"tacos-2",viewValue:"Three"},{value:"tacos-3",viewValue:"Four"}],this.selectedFood=this.foods[2].value,this.codeForOrdinary=no,this.codeForOrdinaryTs=Jn,this.codeForInputVariant=oo,this.codeForInputVariantTs=qn,this.codeForDefaultForm=lo,this.codeForDefaultFormTs=eo,this.codeForBasicHeader=so,this.codeForBasicHeaderTs=to,this.codeForDisabledForm=mo,this.codeForDisabledFormTs=ao,this.codeForLeftIcon=co,this.codeForLeftIconTs=io,this.codeForRightIcon=po,this.codeForRightIconTs=ro,Kw(this.email.statusChanges,this.email.valueChanges).pipe(Qn()).subscribe(()=>this.updateErrorMessage());}updateErrorMessage(){this.email.hasError("required")?this.errorMessage.set("You must enter a value"):this.email.hasError("email")?this.errorMessage.set("Not a valid email"):this.errorMessage.set("");}static{this.\u0275fac=function(U){return new(U||O)};}static{this.\u0275cmp=$_({type:O,selectors:[["app-form-layouts"]],features:[qN([Sl()])],decls:323,vars:26,consts:[["picker",""],[1,"flex","flex-col","gap-6","mb-6"],[3,"isTitle"],["Ctitle",""],["output",""],[1,"text-sm","font-semibold","mb-2","block"],["appearance","outline","color","primary",1,"w-full"],["matInput",""],[1,"text-sm","font-semibold","mb-2","block","mt-3"],["matInput","","type","password"],["color","primary"],[1,"mt-3"],["mat-flat-button","","color","primary"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["appearance","outline",1,"w-full"],["matInput","","placeholder","pat@example.com","required","",3,"blur","formControl"],["matInput","","value","George deo"],["matInput","","type","email"],["matInput","","rows","5"],[1,"grid","grid-cols-12","gap-6"],[1,"col-span-12","sm:col-span-6","lg:col-span-4"],["aria-label","Select an option"],["color","primary","value","1"],["color","primary","value","2"],["color","primary","value","3"],[3,"valueChange","value"],[3,"value"],[1,"p-4","bg-light-primary","rounded-md"],[1,"text-sm","text-primary","flex","items-center","font-semibold"],["name","info-circle",1,"size-5!","me-2","flex"],[1,"grid","grid-cols-12","gap-6","mt-5"],[1,"col-span-12","lg:col-span-6"],["matInput","","type","text"],["value","male"],["value","female"],["value","other"],["value","1","color","primary"],["value","2","color","primary"],["matInput","",3,"matDatepicker"],["matIconSuffix","",3,"for"],[1,"p-4","bg-light-primary","rounded-md","my-5"],[1,"col-span-12"],["value","india"],["value","uk"],["value","africa"],["mat-flat-button","",1,"bg-error","text-white!"],["mat-flat-button","",1,"ms-2"],["matInput","","disabled",""],["matInput","","disabled","","type","email"],["matInput","","disabled","","type","password"],["mat-raised-button","","disabled",""],["matInput","","placeholder","Username"],["matPrefix",""],["name","user",1,"size-5!","flex"],["matInput","","placeholder","Email"],["name","mail",1,"size-5!","flex"],["matInput","","placeholder","Password","type","password"],["name","lock",1,"size-5!","flex"],["matInput","","placeholder","Confirm Password","type","password"],[1,"flex","items-center","gap-2","mt-2","border-t","border-border","pt-5"],["matSuffix",""]],template:function(U,r){if(U&1){let v=QM();ya(0,"div",1)(1,"app-code-view",2)(2,"h4",3),FN(3,"Ordrinary Form"),nf(),ya(4,"div",4)(5,"form")(6,"mat-label",5),FN(7,"Email"),nf(),ya(8,"mat-form-field",6),cD(9,"input",7),ya(10,"mat-hint"),FN(11," We'll never share your email with anyone else."),nf()(),ya(12,"mat-label",8),FN(13,"Password"),nf(),ya(14,"mat-form-field",6),cD(15,"input",9),nf(),ya(16,"mat-checkbox",10),FN(17,"Check Me Out!"),nf(),ya(18,"div",11)(19,"button",12),FN(20,"Submit"),nf()()()(),ya(21,"div",13)(22,"pre"),FN(23,"      "),cD(24,"code",14),FN(25,`
    `),nf()(),ya(26,"div",15)(27,"pre"),FN(28,"      "),cD(29,"code",16),FN(30,`
    `),nf()()(),ya(31,"app-code-view",2)(32,"h4",3),FN(33,"Input Variants"),nf(),ya(34,"div",4)(35,"mat-label",5),FN(36,"Error"),nf(),ya(37,"mat-form-field",17)(38,"input",18),mD("blur",function(){return r.updateErrorMessage()}),nf(),t_(),jM(39,Jo,2,1,"mat-error"),nf()(),ya(40,"div",13)(41,"pre"),FN(42,"      "),cD(43,"code",14),FN(44,`
    `),nf()(),ya(45,"div",15)(46,"pre"),FN(47,"      "),cD(48,"code",16),FN(49,`
    `),nf()()(),ya(50,"app-code-view",2)(51,"h4",3),FN(52,"Default Form"),nf(),ya(53,"div",4)(54,"form")(55,"mat-label",5),FN(56,"Default Text"),nf(),ya(57,"mat-form-field",6),cD(58,"input",19),nf(),ya(59,"mat-label",5),FN(60,"Email"),nf(),ya(61,"mat-form-field",6),cD(62,"input",20),nf(),ya(63,"mat-label",5),FN(64,"Password"),nf(),ya(65,"mat-form-field",6),cD(66,"input",9),nf(),ya(67,"mat-label",5),FN(68,"Textarea"),nf(),ya(69,"mat-form-field",6),cD(70,"textarea",21),nf(),ya(71,"div",22)(72,"div",23)(73,"mat-checkbox",10),FN(74,"Check this custom checkbox"),nf(),ya(75,"mat-checkbox",10),FN(76,"Check this custom checkbox"),nf(),ya(77,"mat-checkbox",10),FN(78,"Check this custom checkbox"),nf()(),ya(79,"div",23)(80,"mat-radio-group",24)(81,"mat-radio-button",25),FN(82,"Toggle this custom radio"),nf(),ya(83,"mat-radio-button",26),FN(84,"Toggle this custom radio"),nf(),ya(85,"mat-radio-button",27),FN(86,"Toggle this custom radio"),nf()()()(),ya(87,"mat-label",8),FN(88,"Select"),nf(),ya(89,"mat-form-field",17)(90,"mat-select",28),GD("valueChange",function(o){return kh(v),jN(r.selectedFood,o)||(r.selectedFood=o),Ph$1(o)}),UM(91,qo,2,2,"mat-option",29,Qo),nf()(),ya(93,"div",11)(94,"button",12),FN(95,"Submit"),nf()()()(),ya(96,"div",13)(97,"pre"),FN(98,"      "),cD(99,"code",14),FN(100,`
    `),nf()(),ya(101,"div",15)(102,"pre"),FN(103,"      "),cD(104,"code",16),FN(105,`
    `),nf()()(),ya(106,"app-code-view",2)(107,"h4",3),FN(108,"Basic Header Form"),nf(),ya(109,"div",4)(110,"div",30)(111,"h5",31),cD(112,"i-tabler",32),FN(113,"Person Info "),nf()(),ya(114,"div",33)(115,"div",34)(116,"mat-label",5),FN(117,"First Name"),nf(),ya(118,"mat-form-field",6),cD(119,"input",35),nf(),ya(120,"mat-label",5),FN(121,"Select Gender"),nf(),ya(122,"mat-form-field",17)(123,"mat-select",36)(124,"mat-option",36),FN(125,"Male"),nf(),ya(126,"mat-option",37),FN(127,"Female"),nf(),ya(128,"mat-option",38),FN(129,"Other"),nf()()(),ya(130,"mat-label",5),FN(131,"Membership"),nf(),ya(132,"mat-radio-group",24)(133,"mat-radio-button",39),FN(134,"Free"),nf(),ya(135,"mat-radio-button",40),FN(136,"Paid"),nf()()(),ya(137,"div",34)(138,"mat-label",5),FN(139,"Last Name"),nf(),ya(140,"mat-form-field",6),cD(141,"input",35),nf(),ya(142,"mat-label",5),FN(143,"Date of Birth"),nf(),ya(144,"mat-form-field",17),cD(145,"input",41)(146,"mat-datepicker-toggle",42)(147,"mat-datepicker",null,0),nf()()(),ya(149,"div",43)(150,"h5",31),cD(151,"i-tabler",32),FN(152,"Address "),nf()(),ya(153,"div",33)(154,"div",44)(155,"mat-label",5),FN(156,"Street"),nf(),ya(157,"mat-form-field",6),cD(158,"input",35),nf()(),ya(159,"div",34)(160,"mat-label",5),FN(161,"City"),nf(),ya(162,"mat-form-field",6),cD(163,"input",35),nf()(),ya(164,"div",34)(165,"mat-label",5),FN(166,"State"),nf(),ya(167,"mat-form-field",6),cD(168,"input",35),nf()(),ya(169,"div",34)(170,"mat-label",5),FN(171,"Post Code"),nf(),ya(172,"mat-form-field",6),cD(173,"input",35),nf()(),ya(174,"div",34)(175,"mat-label",5),FN(176,"Country"),nf(),ya(177,"mat-form-field",17)(178,"mat-select",36)(179,"mat-option",45),FN(180,"India"),nf(),ya(181,"mat-option",46),FN(182,"United Kingdom"),nf(),ya(183,"mat-option",47),FN(184,"Africa"),nf()()()()(),ya(185,"button",48),FN(186,"Cancel"),nf(),ya(187,"button",49),FN(188,"Submit"),nf()(),ya(189,"div",13)(190,"pre"),FN(191,"      "),cD(192,"code",14),FN(193,`
    `),nf()(),ya(194,"div",15)(195,"pre"),FN(196,"      "),cD(197,"code",16),FN(198,`
    `),nf()()(),ya(199,"app-code-view",2)(200,"h4",3),FN(201,"Disabled Form"),nf(),ya(202,"div",4)(203,"form")(204,"mat-label",5),FN(205,"Name"),nf(),ya(206,"mat-form-field",17),cD(207,"input",50),nf(),ya(208,"mat-label",5),FN(209,"Email"),nf(),ya(210,"mat-form-field",17),cD(211,"input",51),nf(),ya(212,"mat-label",5),FN(213,"Password"),nf(),ya(214,"mat-form-field",17),cD(215,"input",52),nf(),ya(216,"button",53),FN(217,"Submit"),nf()()(),ya(218,"div",13)(219,"pre"),FN(220,"      "),cD(221,"code",14),FN(222,`
    `),nf()(),ya(223,"div",15)(224,"pre"),FN(225,"      "),cD(226,"code",16),FN(227,`
    `),nf()()()(),ya(228,"div",22)(229,"div",34)(230,"app-code-view",2)(231,"h4",3),FN(232,"Form with Left Icon"),nf(),ya(233,"div",4)(234,"form")(235,"mat-label",5),FN(236,"Username"),nf(),ya(237,"mat-form-field",17),cD(238,"input",54),ya(239,"mat-icon",55),cD(240,"i-tabler",56),nf()(),ya(241,"mat-label",5),FN(242,"Email"),nf(),ya(243,"mat-form-field",17),cD(244,"input",57),ya(245,"mat-icon",55),cD(246,"i-tabler",58),nf()(),ya(247,"mat-label",5),FN(248,"Password"),nf(),ya(249,"mat-form-field",17),cD(250,"input",59),ya(251,"mat-icon",55),cD(252,"i-tabler",60),nf()(),ya(253,"mat-label",5),FN(254,"Confirm Password"),nf(),ya(255,"mat-form-field",17),cD(256,"input",61),ya(257,"mat-icon",55),cD(258,"i-tabler",60),nf()(),ya(259,"mat-checkbox",10),FN(260,"Remember Me!"),nf(),ya(261,"div",62)(262,"button",12),FN(263,"Submit"),nf(),ya(264,"button",48),FN(265,"Cancel"),nf()()()(),ya(266,"div",13)(267,"pre"),FN(268,"          "),cD(269,"code",14),FN(270,`
        `),nf()(),ya(271,"div",15)(272,"pre"),FN(273,"          "),cD(274,"code",16),FN(275,`
        `),nf()()()(),ya(276,"div",34)(277,"app-code-view",2)(278,"h4",3),FN(279,"Form with Right Icon"),nf(),ya(280,"div",4)(281,"form")(282,"mat-label",5),FN(283,"Username"),nf(),ya(284,"mat-form-field",17),cD(285,"input",54),ya(286,"mat-icon",63),cD(287,"i-tabler",56),nf()(),ya(288,"mat-label",5),FN(289,"Email"),nf(),ya(290,"mat-form-field",17),cD(291,"input",57),ya(292,"mat-icon",63),cD(293,"i-tabler",58),nf()(),ya(294,"mat-label",5),FN(295,"Password"),nf(),ya(296,"mat-form-field",17),cD(297,"input",59),ya(298,"mat-icon",63),cD(299,"i-tabler",60),nf()(),ya(300,"mat-label",5),FN(301,"Confirm Password"),nf(),ya(302,"mat-form-field",17),cD(303,"input",61),ya(304,"mat-icon",63),cD(305,"i-tabler",60),nf()(),ya(306,"mat-checkbox",10),FN(307,"Remember Me!"),nf(),ya(308,"div",62)(309,"button",12),FN(310,"Submit"),nf(),ya(311,"button",48),FN(312,"Cancel"),nf()()()(),ya(313,"div",13)(314,"pre"),FN(315,"          "),cD(316,"code",14),FN(317,`
        `),nf()(),ya(318,"div",15)(319,"pre"),FN(320,"          "),cD(321,"code",16),FN(322,`
        `),nf()()()()();}if(U&2){let v=dN(148);sS(),aD("isTitle",true),sS(23),aD("highlight",r.codeForOrdinary),sS(5),aD("highlightAuto",r.codeForOrdinaryTs),sS(2),aD("isTitle",true),sS(7),aD("formControl",r.email),r_(),sS(),BM(r.email.invalid?39:-1),sS(4),aD("highlight",r.codeForInputVariant),sS(5),aD("highlightAuto",r.codeForInputVariantTs),sS(2),aD("isTitle",true),sS(40),$D("value",r.selectedFood),sS(),$M(r.foods),sS(8),aD("highlight",r.codeForDefaultForm),sS(5),aD("highlightAuto",r.codeForDefaultFormTs),sS(2),aD("isTitle",true),sS(39),aD("matDatepicker",v),sS(),aD("for",v),sS(46),aD("highlight",r.codeForBasicHeader),sS(5),aD("highlightAuto",r.codeForBasicHeaderTs),sS(2),aD("isTitle",true),sS(22),aD("highlight",r.codeForDisabledForm),sS(5),aD("highlightAuto",r.codeForDisabledFormTs),sS(4),aD("isTitle",true),sS(39),aD("highlight",r.codeForLeftIcon),sS(5),aD("highlightAuto",r.codeForLeftIconTs),sS(3),aD("isTitle",true),sS(39),aD("highlight",r.codeForRightIcon),sS(5),aD("highlightAuto",r.codeForRightIconTs);}},dependencies:[Eg,An$1,nn$1,Ld,La,go$1,Oa,tr,nr,pd,gd,_d,Jp,Mo$1,ja$1,fb,Kf,ka,S,$t,eg,Ya,Gn$1,Na,_,oe,he,le,Vh,Oh,jo$1,Dh,Sh,ra,Ht,Ph,Tl],encapsulation:2});}}return O})();var fo=`  import { Component } from '@angular/core';
import { MaterialModule } from '../../../material.module';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';


@Component({
  selector: 'app-form-vertical',
  imports: [
    MaterialModule,
    MatFormFieldModule,
    MatInputModule,
  ],
  templateUrl: './form-vertical.component.html',
})
export class AppFormVerticalComponent {
  constructor() {}
 
}

`,vo=`  import { Component } from '@angular/core';
import { MaterialModule } from '../../../material.module';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { TablerIconComponent } from 'angular-tabler-icons';

@Component({
  selector: 'app-form-vertical',
  imports: [
    MaterialModule,
    MatFormFieldModule,
    MatInputModule,
    TablerIconComponent
  ],
  templateUrl: './form-vertical.component.html',
})
export class AppFormVerticalComponent {
  constructor() {}
 
}

`,ho=` import { Component } from '@angular/core';
import { MaterialModule } from '../../../material.module';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { TablerIconComponent } from 'angular-tabler-icons';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { provideNativeDateAdapter } from '@angular/material/core';

@Component({
  selector: 'app-form-vertical',
  imports: [
    MaterialModule,
    MatFormFieldModule,
    MatInputModule,
    TablerIconComponent,
    MatDatepickerModule
  ],
  templateUrl: './form-vertical.component.html',
  providers: [provideNativeDateAdapter()],
})
export class AppFormVerticalComponent {
  constructor() {}
 
}

`,go=` import { Component } from '@angular/core';
import { MaterialModule } from '../../../material.module';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { TablerIconComponent } from 'angular-tabler-icons';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { provideNativeDateAdapter } from '@angular/material/core';

@Component({
  selector: 'app-form-vertical',
  imports: [
    MaterialModule,
    MatFormFieldModule,
    MatInputModule,
    TablerIconComponent,
    MatDatepickerModule
  ],
  templateUrl: './form-vertical.component.html',
  providers: [provideNativeDateAdapter()],
})
export class AppFormVerticalComponent {
  constructor() {}
 
}

`,Mi=`  import { Component } from '@angular/core';
import { MaterialModule } from '../../../material.module';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { TablerIconComponent } from 'angular-tabler-icons';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { provideNativeDateAdapter } from '@angular/material/core';

@Component({
  selector: 'app-form-horizontal',
  imports: [
    MaterialModule,
    MatFormFieldModule,
    MatInputModule,
    MatCheckboxModule,
    TablerIconComponent,
    MatDatepickerModule
  ],
  templateUrl: './form-horizontal.component.html',
  providers: [provideNativeDateAdapter()],
})
export class AppFormHorizontalComponent {
  constructor() {}

   step = 0;

  setStep(index: number) {
    this.step = index;
  }

  nextStep() {
    this.step++;
  }

  prevStep() {
    this.step--;
  }

  panelOpenState = false;
 
}

`;var bo=`    <form>
          <div class="grid grid-cols-12 gap-6">
            <div class="col-span-12 flex items-center">
              <mat-label class="text-sm font-semibold block mb-2">Name</mat-label>
            </div>
            <div class="col-span-12">
              <mat-form-field appearance="outline" class="w-full">
                <input matInput placeholder="John Deo" />
              </mat-form-field>
            </div>
          </div>
          <div class="grid grid-cols-12 gap-6">
            <div class="col-span-12 flex items-center">
              <mat-label class="text-sm font-semibold block mb-2"
                >Company</mat-label
              >
            </div>
            <div class="col-span-12">
              <mat-form-field appearance="outline" class="w-full">
                <input matInput placeholder="ACME Inc." />
              </mat-form-field>
            </div>
          </div>
          <div class="grid grid-cols-12 gap-6">
            <div class="col-span-12 flex items-center">
              <mat-label class="text-sm font-semibold block mb-2">Email</mat-label>
            </div>
            <div class="col-span-12">
              <mat-form-field appearance="outline" class="w-full">
                <input matInput placeholder="john.deo" type="email" />
                <span matTextSuffix>&#64;exmaple.com</span>
              </mat-form-field>
            </div>
          </div>
          <div class="grid grid-cols-12 gap-6">
            <div class="col-span-12 flex items-center">
              <mat-label class="text-sm font-semibold block mb-2"
                >Phone No</mat-label
              >
            </div>
            <div class="col-span-12">
              <mat-form-field appearance="outline" class="w-full">
                <input matInput placeholder="123 4561 123" />
              </mat-form-field>
            </div>
          </div>
          <div class="grid grid-cols-12 gap-6">
            <div class="col-span-12 flex items-center">
              <mat-label class="text-sm font-semibold block mb-2"
                >Message
              </mat-label>
            </div>
            <div class="col-span-12">
              <mat-form-field appearance="outline" class="w-full">
                <textarea
                  rows="5"
                  matInput
                  placeholder="Hi, Do you have a moment to talk Deo ?"
                ></textarea>
              </mat-form-field>
            </div>
          </div>
          <div class="grid grid-cols-12 gap-6 justify-end">
            <div class="col-span-12">
              <button mat-flat-button>Send</button>
            </div>
          </div>
        </form>
`,xo=`    <form>
          <div class="grid grid-cols-12 gap-6">
            <div class="col-span-12 flex items-center">
              <mat-label class="text-sm font-semibold block mb-2">Name</mat-label>
            </div>
            <div class="col-span-12">
              <mat-form-field appearance="outline" class="w-full">
                <input matInput placeholder="John Deo" />
                <mat-icon matPrefix class="opacity-50">
                  <i-tabler name="user" class="size-5! flex"></i-tabler>
                </mat-icon>
              </mat-form-field>
            </div>
          </div>
          <div class="grid grid-cols-12 gap-6">
            <div class="col-span-12 flex items-center">
              <mat-label class="text-sm font-semibold block mb-2"
                >Company</mat-label
              >
            </div>
            <div class="col-span-12">
              <mat-form-field appearance="outline" class="w-full">
                <input matInput placeholder="ACME Inc." />
                <mat-icon matPrefix class="opacity-50">
                  <i-tabler
                    name="building-arch"
                    class="size-5! flex"
                  ></i-tabler>
                </mat-icon>
              </mat-form-field>
            </div>
          </div>
          <div class="grid grid-cols-12 gap-6">
            <div class="col-span-12 flex items-center">
              <mat-label class="text-sm font-semibold block mb-2">Email</mat-label>
            </div>
            <div class="col-span-12">
              <mat-form-field appearance="outline" class="w-full">
                <input matInput placeholder="john.deo" type="email" />
                <mat-icon matPrefix class="opacity-50">
                  <i-tabler name="mail" class="size-5! flex"></i-tabler>
                </mat-icon>
              </mat-form-field>
            </div>
          </div>
          <div class="grid grid-cols-12 gap-6">
            <div class="col-span-12 flex items-center">
              <mat-label class="text-sm font-semibold block mb-2"
                >Phone No</mat-label
              >
            </div>
            <div class="col-span-12">
              <mat-form-field appearance="outline" class="w-full">
                <input matInput placeholder="123 4561 123" />
                <mat-icon matPrefix class="opacity-50">
                  <i-tabler name="phone" class="size-5! flex"></i-tabler>
                </mat-icon>
              </mat-form-field>
            </div>
          </div>
          <div class="grid grid-cols-12 gap-6">
            <div class="col-span-12 flex items-center">
              <mat-label class="text-sm font-semibold block mb-2"
                >Message
              </mat-label>
            </div>
            <div class="col-span-12">
              <mat-form-field appearance="outline" class="w-full">
                <textarea
                  rows="5"
                  matInput
                  placeholder="Hi, Do you have a moment to talk Deo ?"
                ></textarea>
                <mat-icon matPrefix class="opacity-50">
                  <i-tabler name="message-2" class="size-5! flex"></i-tabler>
                </mat-icon>
              </mat-form-field>
            </div>
          </div>
          <div class="grid grid-cols-12 gap-6 justify-end">
            <div class="col-span-12">
              <button mat-flat-button>Send</button>
            </div>
          </div>
        </form>
`,yo=`      <mat-card class="mb-0!">
          <mat-card-content>
            <h4 class="text-base m-0 font-semibold mb-4">Account Details</h4>

            <div class="grid grid-cols-12 gap-6">
              <div class="col-span-12 flex items-center">
                <mat-label class="text-sm font-semibold block mb-2"
                  >Username
                </mat-label>
              </div>
              <div class="col-span-12">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="John Deo" />
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 gap-6">
              <div class="col-span-12 flex items-center">
                <mat-label class="text-sm font-semibold block mb-2"
                  >Email</mat-label
                >
              </div>
              <div class="col-span-12">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="john.deo" type="email" />
                  <span matTextSuffix>&#64;exmaple.com</span>
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 gap-6">
              <div class="col-span-12 flex items-center">
                <mat-label class="text-sm font-semibold block mb-2"
                  >Password
                </mat-label>
              </div>
              <div class="col-span-12">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput [type]="hide ? 'password' : 'text'" />
                  <button
                    mat-icon-button
                    matSuffix
                    (click)="hide = !hide"
                    [attr.aria-label]="'Hide password'"
                    [attr.aria-pressed]="hide"
                  >
                    <mat-icon class="opacity-50">{{
                      hide ? "visibility_off" : "visibility"
                    }}</mat-icon>
                  </button>
                </mat-form-field>
              </div>
            </div>
          </mat-card-content>
          <mat-card-content class="border-t border-border">
            <h4 class="text-base m-0 font-semibold mb-4">Personal Info</h4>
            <div class="grid grid-cols-12 gap-6">
              <div class="col-span-12 flex items-center">
                <mat-label class="text-sm font-semibold block mb-2"
                  >Full Name
                </mat-label>
              </div>
              <div class="col-span-12">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="John Deo" />
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 gap-6">
              <div class="col-span-12 flex items-center">
                <mat-label class="text-sm font-semibold block mb-2"
                  >Country
                </mat-label>
              </div>
              <div class="col-span-12">
                <mat-form-field appearance="outline" class="w-full">
                  <mat-select value="0">
                    <mat-option value="0"></mat-option>
                    <mat-option value="1">India</mat-option>
                    <mat-option value="2">Africa</mat-option>
                    <mat-option value="3">United Kingdom</mat-option>
                  </mat-select>
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 gap-6">
              <div class="col-span-12 flex items-center">
                <mat-label class="text-sm font-semibold block mb-2"
                  >Birth Date
                </mat-label>
              </div>
              <div class="col-span-12">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput [matDatepicker]="birthpicker" />
                  <mat-datepicker-toggle
                    matIconSuffix
                    [for]="birthpicker"
                  ></mat-datepicker-toggle>
                  <mat-datepicker #birthpicker></mat-datepicker>
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 gap-6">
              <div class="col-span-12 flex items-center">
                <mat-label class="text-sm font-semibold block mb-2"
                  >Phone no
                </mat-label>
              </div>
              <div class="col-span-12">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="123 4567 123" />
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 gap-6 justify-end">
              <div class="col-span-12">
                <button mat-flat-button>Submit</button>
                <button mat-flat-button class="bg-error text-white! ms-2">
                  Cancel
                </button>
              </div>
            </div>
          </mat-card-content>
        </mat-card>
`,So=`      <mat-card class="mb-0!">
          <mat-card-content>
            <h4 class="text-base m-0 font-semibold mb-4">Account Details</h4>
    
            <div class="grid grid-cols-12 gap-6">
              <div class="col-span-12 flex items-center justify-end">
                <mat-label class="text-sm font-semibold block mb-2"
                  >Username
                </mat-label>
              </div>
              <div class="col-span-12">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="John Deo" />
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 gap-6">
              <div class="col-span-12 flex items-center justify-end">
                <mat-label class="text-sm font-semibold block mb-2">Email</mat-label>
              </div>
              <div class="col-span-12">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="john.deo" type="email" />
                  <span matTextSuffix>&#64;exmaple.com</span>
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 gap-6">
              <div class="col-span-12 flex items-center justify-end">
                <mat-label class="text-sm font-semibold block mb-2"
                  >Password
                </mat-label>
              </div>
              <div class="col-span-12">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput [type]="alignhide ? 'password' : 'text'" />
                  <button
                    mat-icon-button
                    matSuffix
                    (click)="alignhide = !alignhide"
                    [attr.aria-label]="'Hide password'"
                    [attr.aria-pressed]="alignhide"
                  >
                    <mat-icon class="opacity-50">{{
                      alignhide ? "visibility_off" : "visibility"
                    }}</mat-icon>
                  </button>
                </mat-form-field>
              </div>
            </div>
          </mat-card-content>
          <mat-card-content class="border-t border-border">
            <h4 class="text-base m-0 font-semibold mb-4">Personal Info</h4>
            <div class="grid grid-cols-12 gap-6">
              <div class="col-span-12 flex items-center justify-end">
                <mat-label class="text-sm font-semibold block mb-2"
                  >Full Name
                </mat-label>
              </div>
              <div class="col-span-12">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="John Deo" />
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 gap-6">
              <div class="col-span-12 flex items-center justify-end">
                <mat-label class="text-sm font-semibold block mb-2"
                  >Country
                </mat-label>
              </div>
              <div class="col-span-12">
                <mat-form-field appearance="outline" class="w-full">
                  <mat-select value="0">
                    <mat-option value="0"></mat-option>
                    <mat-option value="1">India</mat-option>
                    <mat-option value="2">Africa</mat-option>
                    <mat-option value="3">United Kingdom</mat-option>
                  </mat-select>
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 gap-6">
              <div class="col-span-12 flex items-center justify-end">
                <mat-label class="text-sm font-semibold block mb-2"
                  >Birth Date
                </mat-label>
              </div>
              <div class="col-span-12">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput [matDatepicker]="birthpicker2" />
                  <mat-datepicker-toggle
                    matIconSuffix
                    [for]="birthpicker2"
                  ></mat-datepicker-toggle>
                  <mat-datepicker #birthpicker2></mat-datepicker>
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 gap-6">
              <div class="col-span-12 flex items-center justify-end">
                <mat-label class="text-sm font-semibold block mb-2"
                  >Phone no
                </mat-label>
              </div>
              <div class="col-span-12">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="123 4567 123" />
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 gap-6 justify-end">
              <div class="col-span-12">
                <button mat-flat-button>Submit</button>
                <button mat-flat-button class="bg-error text-white! ms-2">Cancel</button>
              </div>
            </div>
          </mat-card-content>
         </mat-card>
`,Eo=`      <mat-accordion>
      <mat-expansion-panel
        class="cardWithShadow"
        [expanded]="step === 0"
        (opened)="panelOpenState = true"
        (closed)="panelOpenState = false"
        hideToggle
      >
        <mat-expansion-panel-header>
          <mat-panel-title class="font-semibold text-base"
            >Delivery Address
          </mat-panel-title>
        </mat-expansion-panel-header>

        <div class="grid grid-cols-12 gap-6">
          <div class="col-span-12 lg:col-span-6 sm:col-span-6">
            <div class="grid grid-cols-12 gap-6">
              <div class="col-span-12 flex items-center">
                <mat-label class="text-sm font-semibold block mb-2"
                  >Full Name
                </mat-label>
              </div>
              <div class="col-span-12">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="John Deo" />
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 gap-6">
              <div class="col-span-12 flex items-center">
                <mat-label class="text-sm font-semibold block mb-2"
                  >Address
                </mat-label>
              </div>
              <div class="col-span-12">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="150 Foot Ring Road" />
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 gap-6">
              <div class="col-span-12 flex items-center">
                <mat-label class="text-sm font-semibold block mb-2"
                  >City
                </mat-label>
              </div>
              <div class="col-span-12">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="Jackson" />
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 gap-6">
              <div class="col-span-12 flex items-center">
                <mat-label class="text-sm font-semibold block mb-2"
                  >Address Type
                </mat-label>
              </div>
              <div class="col-span-12">
                <mat-radio-group aria-label="Select an option" class="mt-2">
                  <mat-radio-button value="1" color="primary"
                    >Home (All day delivery)</mat-radio-button
                  >
                  <mat-radio-button value="2" color="primary"
                    >Office (Delivery between 10 AM - 5 PM)</mat-radio-button
                  >
                </mat-radio-group>
              </div>
            </div>
          </div>
          <div class="col-span-12 lg:col-span-6 sm:col-span-6">
            <div class="grid grid-cols-12 gap-6">
              <div class="col-span-12 flex items-center">
                <mat-label class="text-sm font-semibold block mb-2"
                  >Phone
                </mat-label>
              </div>
              <div class="col-span-12">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="123 4561 213" />
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 gap-6">
              <div class="col-span-12 flex items-center">
                <mat-label class="text-sm font-semibold block mb-2"
                  >Pincode
                </mat-label>
              </div>
              <div class="col-span-12">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="630012" />
                </mat-form-field>
              </div>
            </div>
            <div class="grid grid-cols-12 gap-6">
              <div class="col-span-12 flex items-center">
                <mat-label class="text-sm font-semibold block mb-2"
                  >Landmark
                </mat-label>
              </div>
              <div class="col-span-12">
                <mat-form-field appearance="outline" class="w-full">
                  <input matInput placeholder="Nr. wall street" />
                </mat-form-field>
              </div>
            </div>
          </div>
        </div>

        <mat-action-row>
          <button mat-flat-button (click)="nextStep()">Next</button>
        </mat-action-row>
      </mat-expansion-panel>

      <mat-expansion-panel
        class="cardWithShadow"
        [expanded]="step === 1"
        (opened)="panelOpenState = true"
        (closed)="panelOpenState = false"
        hideToggle
      >
        <mat-expansion-panel-header>
          <mat-panel-title class="font-semibold text-base"
            >Delivery Options
          </mat-panel-title>
        </mat-expansion-panel-header>

        <mat-radio-group aria-label="Select an option" class="mt-2">
          <mat-radio-button value="1" color="primary"
            >Standard 3-5 Days</mat-radio-button
          >
          <mat-radio-button value="2" color="primary">Express</mat-radio-button>
          <mat-radio-button value="3" color="primary"
            >Overnight</mat-radio-button
          >
        </mat-radio-group>

        <mat-action-row>
          <button
            mat-flat-button
            class="bg-error text-white!"
            (click)="prevStep()"
          >
            Previous
          </button>
          <button mat-flat-button (click)="nextStep()">Next</button>
        </mat-action-row>
      </mat-expansion-panel>

      <mat-expansion-panel
        class="cardWithShadow"
        [expanded]="step === 2"
        (opened)="panelOpenState = true"
        (closed)="panelOpenState = false"
        hideToggle
      >
        <mat-expansion-panel-header>
          <mat-panel-title class="font-semibold text-base"
            >Payment Method
          </mat-panel-title>
        </mat-expansion-panel-header>

        <mat-radio-group aria-label="Select an option" class="mt-2">
          <mat-radio-button value="1" color="primary"
            >Credit/Debit/ATM Card
          </mat-radio-button>
          <mat-radio-button value="2" color="primary"
            >Cash on Delivery</mat-radio-button
          >
        </mat-radio-group>

        <div class="grid grid-cols-12 gap-6 mt-3">
          <div class="col-span-12 sm:col-span-9">
            <!-- input -->
            <mat-label class="text-sm font-semibold mb-2 block"
              >Card Number</mat-label
            >
            <mat-form-field appearance="outline" class="w-full" color="primary">
              <input matInput type="text" placeholder="123 200 540 620" />
            </mat-form-field>
            <div class="grid grid-cols-12 gap-6 mt-3">
              <div class="col-span-12 sm:col-span-6">
                <!-- input -->
                <mat-label class="text-sm font-semibold mb-2 block">Name</mat-label>
                <mat-form-field
                  appearance="outline"
                  class="w-full"
                  color="primary"
                >
                  <input matInput type="text" placeholder="John Deo" />
                </mat-form-field>
              </div>
              <div class="col-span-12 sm:col-span-3">
                <!-- input -->
                <mat-label class="text-sm font-semibold mb-2 block"
                  >Exp. Date</mat-label
                >
                <mat-form-field
                  appearance="outline"
                  class="w-full"
                  color="primary"
                >
                  <input matInput type="text" placeholder="MM/YY" />
                </mat-form-field>
              </div>
              <div class="col-span-12 sm:col-span-3">
                <!-- input -->
                <mat-label class="text-sm font-semibold mb-2 block"
                  >CCV Code</mat-label
                >
                <mat-form-field
                  appearance="outline"
                  class="w-full"
                  color="primary"
                >
                  <input matInput type="text" placeholder="2501" />
                  <mat-icon matSuffix class="opacity-50">
                    <i-tabler
                      name="info-square-rounded"
                      class="size-5! flex"
                    ></i-tabler>
                  </mat-icon>
                </mat-form-field>
              </div>
            </div>
          </div>
        </div>

        <mat-action-row>
          <button
            mat-flat-button
            class="bg-error text-white!"
            (click)="prevStep()"
          >
            Previous
          </button>
          <button mat-flat-button (click)="nextStep()">End</button>
        </mat-action-row>
      </mat-expansion-panel>
    </mat-accordion>
`,To=`      <mat-tab-group
      mat-stretch-tabs="false"
      mat-align-tabs="start"
      animationDuration="0ms"
    >
      <mat-tab label="Personal Info">
        <mat-card-content>
          <div class="grid grid-cols-12 gap-6">
            <div class="col-span-12 lg:col-span-6">
              <div class="grid grid-cols-12 gap-6">
                <div class="col-span-12 flex items-center">
                  <mat-label class="text-sm font-semibold block mb-2"
                    >First Name
                  </mat-label>
                </div>
                <div class="col-span-12">
                  <mat-form-field appearance="outline" class="w-full">
                    <input matInput placeholder="John" />
                  </mat-form-field>
                </div>
              </div>
              <div class="grid grid-cols-12 gap-6">
                <div class="col-span-12 flex items-center">
                  <mat-label class="text-sm font-semibold block mb-2"
                    >Country
                  </mat-label>
                </div>
                <div class="col-span-12">
                  <mat-form-field appearance="outline" class="w-full">
                    <mat-select value="1">
                      <mat-option value="1"></mat-option>
                      <mat-option value="in">India</mat-option>
                      <mat-option value="fr">France</mat-option>
                      <mat-option value="af">Africa</mat-option>
                    </mat-select>
                  </mat-form-field>
                </div>
              </div>
              <div class="grid grid-cols-12 gap-6">
                <div class="col-span-12 flex items-center">
                  <mat-label class="text-sm font-semibold block mb-2"
                    >Birth Date
                  </mat-label>
                </div>
                <div class="col-span-12">
                  <mat-form-field appearance="outline" class="w-full">
                    <input matInput [matDatepicker]="birthpicker3" />
                    <mat-datepicker-toggle
                      matIconSuffix
                      [for]="birthpicker3"
                    ></mat-datepicker-toggle>
                    <mat-datepicker #birthpicker3></mat-datepicker>
                  </mat-form-field>
                </div>
              </div>
            </div>
            <div class="col-span-12 lg:col-span-6">
              <div class="grid grid-cols-12 gap-6">
                <div class="col-span-12 flex items-center">
                  <mat-label class="text-sm font-semibold block mb-2"
                    >Last Name
                  </mat-label>
                </div>
                <div class="col-span-12">
                  <mat-form-field appearance="outline" class="w-full">
                    <input matInput placeholder="Deo" />
                  </mat-form-field>
                </div>
              </div>
              <div class="grid grid-cols-12 gap-6">
                <div class="col-span-12 flex items-center">
                  <mat-label class="text-sm font-semibold block mb-2"
                    >Language
                  </mat-label>
                </div>
                <div class="col-span-12">
                  <mat-form-field appearance="outline" class="w-full">
                    <mat-select value="en">
                      <mat-option value="en">English</mat-option>
                      <mat-option value="fr">French</mat-option>
                    </mat-select>
                  </mat-form-field>
                </div>
              </div>
              <div class="grid grid-cols-12 gap-6">
                <div class="col-span-12 flex items-center">
                  <mat-label class="text-sm font-semibold block mb-2"
                    >Phone no
                  </mat-label>
                </div>
                <div class="col-span-12">
                  <mat-form-field appearance="outline" class="w-full">
                    <input matInput placeholder="123 4560 123" />
                  </mat-form-field>
                </div>
              </div>
            </div>
          </div>
          <div class="mt-3 text-right rtl:text-left">
            <button mat-flat-button>Submit</button>
            <button mat-flat-button class="bg-error text-white! ms-2">
              Cancel
            </button>
          </div>
        </mat-card-content>
      </mat-tab>
      <mat-tab label="Account Details">
        <mat-card-content>
          <div class="grid grid-cols-12 gap-6">
            <div class="col-span-12 lg:col-span-6">
              <div class="grid grid-cols-12 gap-6">
                <div class="col-span-12 flex items-center">
                  <mat-label class="text-sm font-semibold block mb-2"
                    >Username
                  </mat-label>
                </div>
                <div class="col-span-12">
                  <mat-form-field appearance="outline" class="w-full">
                    <input matInput placeholder="John.Deo" />
                  </mat-form-field>
                </div>
              </div>
              <div class="grid grid-cols-12 gap-6">
                <div class="col-span-12 flex items-center">
                  <mat-label class="text-sm font-semibold block mb-2"
                    >Password
                  </mat-label>
                </div>
                <div class="col-span-12">
                  <mat-form-field appearance="outline" class="w-full">
                    <input matInput [type]="hide2 ? 'password' : 'text'" />
                    <button
                      mat-icon-button
                      matSuffix
                      (click)="hide2 = !hide2"
                      [attr.aria-label]="'Hide password'"
                      [attr.aria-pressed]="hide2"
                    >
                      <mat-icon class="opacity-50">{{
                        hide2 ? "visibility_off" : "visibility"
                      }}</mat-icon>
                    </button>
                  </mat-form-field>
                </div>
              </div>
            </div>
            <div class="col-span-12 lg:col-span-6">
              <div class="grid grid-cols-12 gap-6">
                <div class="col-span-12 flex items-center">
                  <mat-label class="text-sm font-semibold block mb-2"
                    >Email
                  </mat-label>
                </div>
                <div class="col-span-12">
                  <mat-form-field appearance="outline" class="w-full">
                    <input matInput placeholder="john.deo" />
                    <span matTextSuffix>&#64;exmaple.com</span>
                  </mat-form-field>
                </div>
              </div>
              <div class="grid grid-cols-12 gap-6">
                <div class="col-span-12 flex items-center">
                  <mat-label class="text-sm font-semibold block mb-2"
                    >Confirm
                  </mat-label>
                </div>
                <div class="col-span-12">
                  <mat-form-field appearance="outline" class="w-full">
                    <input matInput [type]="hide ? 'password' : 'text'" />
                    <button
                      mat-icon-button
                      matSuffix
                      (click)="conhide = !conhide"
                      [attr.aria-label]="'Hide password'"
                      [attr.aria-pressed]="conhide"
                    >
                      <mat-icon class="opacity-50">{{
                        conhide ? "visibility_off" : "visibility"
                      }}</mat-icon>
                    </button>
                  </mat-form-field>
                </div>
              </div>
            </div>
          </div>
          <div class="mt-3 text-right rtl:text-left">
            <button mat-flat-button>Submit</button>
            <button mat-flat-button class="bg-error text-white! ms-2">
              Cancel
            </button>
          </div>
        </mat-card-content>
      </mat-tab>
      <mat-tab label="Social Links">
        <mat-card-content>
          <div class="grid grid-cols-12 gap-6">
            <div class="col-span-12 lg:col-span-6">
              <div class="grid grid-cols-12 gap-6">
                <div class="col-span-12 flex items-center">
                  <mat-label class="text-sm font-semibold block mb-2"
                    >Twitter
                  </mat-label>
                </div>
                <div class="col-span-12">
                  <mat-form-field appearance="outline" class="w-full">
                    <input matInput placeholder="https://twitter.com/abc" />
                  </mat-form-field>
                </div>
              </div>
            </div>
            <div class="col-span-12 lg:col-span-6">
              <div class="grid grid-cols-12 gap-6">
                <div class="col-span-12 flex items-center">
                  <mat-label class="text-sm font-semibold block mb-2"
                    >Facebook
                  </mat-label>
                </div>
                <div class="col-span-12">
                  <mat-form-field appearance="outline" class="w-full">
                    <input matInput placeholder="https://facebook.com/abc" />
                  </mat-form-field>
                </div>
              </div>
            </div>
            <div class="col-span-12 lg:col-span-6">
              <div class="grid grid-cols-12 gap-6">
                <div class="col-span-12 flex items-center">
                  <mat-label class="text-sm font-semibold block mb-2"
                    >Google
                  </mat-label>
                </div>
                <div class="col-span-12">
                  <mat-form-field appearance="outline" class="w-full">
                    <input matInput placeholder="https://plus.google.com/abc" />
                  </mat-form-field>
                </div>
              </div>
            </div>
            <div class="col-span-12 lg:col-span-6">
              <div class="grid grid-cols-12 gap-6">
                <div class="col-span-12 flex items-center">
                  <mat-label class="text-sm font-semibold block mb-2"
                    >Linkedin
                  </mat-label>
                </div>
                <div class="col-span-12">
                  <mat-form-field appearance="outline" class="w-full">
                    <input matInput placeholder="https://linkedin.com/abc" />
                  </mat-form-field>
                </div>
              </div>
            </div>
            <div class="col-span-12 lg:col-span-6">
              <div class="grid grid-cols-12 gap-6">
                <div class="col-span-12 flex items-center">
                  <mat-label class="text-sm font-semibold block mb-2"
                    >Instagram
                  </mat-label>
                </div>
                <div class="col-span-12">
                  <mat-form-field appearance="outline" class="w-full">
                    <input matInput placeholder="https://instagram.com/abc" />
                  </mat-form-field>
                </div>
              </div>
            </div>
            <div class="col-span-12 lg:col-span-6">
              <div class="grid grid-cols-12 gap-6">
                <div class="col-span-12 flex items-center">
                  <mat-label class="text-sm font-semibold block mb-2"
                    >Quora
                  </mat-label>
                </div>
                <div class="col-span-12">
                  <mat-form-field appearance="outline" class="w-full">
                    <input matInput placeholder="https://quora.com/abc" />
                  </mat-form-field>
                </div>
              </div>
            </div>
          </div>
          <div class="mt-3 text-right rtl:text-left">
            <button mat-flat-button>Submit</button>
            <button mat-flat-button class="bg-error text-white! ms-2">
              Cancel
            </button>
          </div>
        </mat-card-content>
      </mat-tab>
    </mat-tab-group>
`;var Co=(()=>{class O{constructor(){this.hide=true,this.hide2=true,this.conhide=true,this.alignhide=true,this.step=0,this.panelOpenState=false,this.codeForBasicLayout=bo,this.codeForBasicLayoutTs=fo,this.codeForBasicwithIcons=xo,this.codeForBasicwithIconsTs=vo,this.codeForFormSeparator=yo,this.codeForFormSeparatorTs=ho,this.codeForFormLabelAlign=So,this.codeForFormLabelAlignTs=go,this.codeForCollpaseForm=Eo,this.codeForCollpaseFormTs=Mi,this.codeForFormwithTabs=To,this.codeForFormwithTabsTs=Mi;}setStep(E){this.step=E;}nextStep(){this.step++;}prevStep(){this.step--;}static{this.\u0275fac=function(U){return new(U||O)};}static{this.\u0275cmp=$_({type:O,selectors:[["app-form-vertical"]],features:[qN([Sl()])],decls:621,vars:41,consts:[["birthpicker",""],["birthpicker2",""],["birthpicker3",""],[1,"grid","grid-cols-12","gap-6"],[1,"col-span-12","lg:col-span-6"],[3,"isTitle"],["Ctitle",""],["output",""],[1,"grid","grid-cols-12"],[1,"col-span-12","flex","items-center"],[1,"text-sm","font-semibold","block","mb-2"],[1,"col-span-12"],["appearance","outline",1,"w-full"],["matInput","","placeholder","John Deo"],["matInput","","placeholder","ACME Inc."],["matInput","","placeholder","john.deo","type","email"],["matTextSuffix",""],["matInput","","placeholder","123 4561 123"],["rows","5","matInput","","placeholder","Hi, Do you have a moment to talk Deo ?"],[1,"grid","grid-cols-12","gap-6","justify-end"],["mat-flat-button",""],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["matPrefix","",1,"opacity-50"],["name","user",1,"size-5!","flex"],["name","building-arch",1,"size-5!","flex"],["name","mail",1,"size-5!","flex"],["name","phone",1,"size-5!","flex"],["name","message-2",1,"size-5!","flex"],[1,"mb-0!"],[1,"text-base","m-0","font-semibold","mb-4"],["matInput","",3,"type"],["mat-icon-button","","matSuffix","",3,"click"],[1,"opacity-50"],[1,"border-t","border-border"],["value","0"],["value","1"],["value","2"],["value","3"],["matInput","",3,"matDatepicker"],["matIconSuffix","",3,"for"],["matInput","","placeholder","123 4567 123"],["mat-flat-button","",1,"bg-error","text-white!","ms-2"],[1,"col-span-12","flex","items-center","justify-end"],[1,"my-6"],["hideToggle","",1,"cardWithShadow",3,"opened","closed","expanded"],[1,"font-semibold","text-base"],[1,"col-span-12","sm:col-span-6"],["matInput","","placeholder","150 Foot Ring Road"],["matInput","","placeholder","Jackson"],["aria-label","Select an option",1,"mt-2"],["value","1","color","primary"],["value","2","color","primary"],["matInput","","placeholder","123 4561 213"],["matInput","","placeholder","630012"],["matInput","","placeholder","Nr. wall street"],["mat-flat-button","",3,"click"],["value","3","color","primary"],["mat-flat-button","",1,"bg-error","text-white!",3,"click"],[1,"grid","grid-cols-12","gap-6","mt-3"],[1,"col-span-12","sm:col-span-9"],[1,"text-sm","font-semibold","mb-2","block"],["appearance","outline","color","primary",1,"w-full"],["matInput","","type","text","placeholder","123 200 540 620"],["matInput","","type","text","placeholder","John Deo"],[1,"col-span-12","sm:col-span-3"],["matInput","","type","text","placeholder","MM/YY"],["matInput","","type","text","placeholder","2501"],["matSuffix","",1,"opacity-50"],["name","info-square-rounded",1,"size-5!","flex"],["mat-stretch-tabs","false","mat-align-tabs","start","animationDuration","0ms"],["label","Personal Info"],["matInput","","placeholder","John"],["value","in"],["value","fr"],["value","af"],["matInput","","placeholder","Deo"],["value","en"],["matInput","","placeholder","123 4560 123"],[1,"mt-3","text-right","rtl:text-left"],["label","Account Details"],["matInput","","placeholder","John.Deo"],["matInput","","placeholder","john.deo"],["label","Social Links"],["matInput","","placeholder","https://twitter.com/abc"],["matInput","","placeholder","https://facebook.com/abc"],["matInput","","placeholder","https://plus.google.com/abc"],["matInput","","placeholder","https://linkedin.com/abc"],["matInput","","placeholder","https://instagram.com/abc"],["matInput","","placeholder","https://quora.com/abc"]],template:function(U,r){if(U&1&&(ya(0,"div",3)(1,"div",4)(2,"app-code-view",5)(3,"h4",6),FN(4,"Basic Layout"),nf(),ya(5,"div",7)(6,"form")(7,"div",8)(8,"div",9)(9,"mat-label",10),FN(10,"Name"),nf()(),ya(11,"div",11)(12,"mat-form-field",12),cD(13,"input",13),nf()()(),ya(14,"div",8)(15,"div",9)(16,"mat-label",10),FN(17,"Company"),nf()(),ya(18,"div",11)(19,"mat-form-field",12),cD(20,"input",14),nf()()(),ya(21,"div",8)(22,"div",9)(23,"mat-label",10),FN(24,"Email"),nf()(),ya(25,"div",11)(26,"mat-form-field",12),cD(27,"input",15),ya(28,"span",16),FN(29,"@exmaple.com"),nf()()()(),ya(30,"div",8)(31,"div",9)(32,"mat-label",10),FN(33,"Phone No"),nf()(),ya(34,"div",11)(35,"mat-form-field",12),cD(36,"input",17),nf()()(),ya(37,"div",8)(38,"div",9)(39,"mat-label",10),FN(40,"Message "),nf()(),ya(41,"div",11)(42,"mat-form-field",12),cD(43,"textarea",18),nf()()(),ya(44,"div",19)(45,"div",11)(46,"button",20),FN(47,"Send"),nf()()()()(),ya(48,"div",21)(49,"pre"),FN(50,"          "),cD(51,"code",22),FN(52,`
        `),nf()(),ya(53,"div",23)(54,"pre"),FN(55,"          "),cD(56,"code",24),FN(57,`
        `),nf()()()(),ya(58,"div",4)(59,"app-code-view",5)(60,"h4",6),FN(61,"Basic with Icons"),nf(),ya(62,"div",7)(63,"form")(64,"div",8)(65,"div",9)(66,"mat-label",10),FN(67,"Name"),nf()(),ya(68,"div",11)(69,"mat-form-field",12),cD(70,"input",13),ya(71,"mat-icon",25),cD(72,"i-tabler",26),nf()()()(),ya(73,"div",8)(74,"div",9)(75,"mat-label",10),FN(76,"Company"),nf()(),ya(77,"div",11)(78,"mat-form-field",12),cD(79,"input",14),ya(80,"mat-icon",25),cD(81,"i-tabler",27),nf()()()(),ya(82,"div",8)(83,"div",9)(84,"mat-label",10),FN(85,"Email"),nf()(),ya(86,"div",11)(87,"mat-form-field",12),cD(88,"input",15),ya(89,"mat-icon",25),cD(90,"i-tabler",28),nf()()()(),ya(91,"div",8)(92,"div",9)(93,"mat-label",10),FN(94,"Phone No"),nf()(),ya(95,"div",11)(96,"mat-form-field",12),cD(97,"input",17),ya(98,"mat-icon",25),cD(99,"i-tabler",29),nf()()()(),ya(100,"div",8)(101,"div",9)(102,"mat-label",10),FN(103,"Message "),nf()(),ya(104,"div",11)(105,"mat-form-field",12),cD(106,"textarea",18),ya(107,"mat-icon",25),cD(108,"i-tabler",30),nf()()()(),ya(109,"div",19)(110,"div",11)(111,"button",20),FN(112,"Send"),nf()()()()(),ya(113,"div",21)(114,"pre"),FN(115,"          "),cD(116,"code",22),FN(117,`
        `),nf()(),ya(118,"div",23)(119,"pre"),FN(120,"          "),cD(121,"code",24),FN(122,`
        `),nf()()()(),ya(123,"div",4)(124,"app-code-view",5)(125,"h4",6),FN(126,"Form Separator"),nf(),ya(127,"div",7)(128,"mat-card",31)(129,"mat-card-content")(130,"h4",32),FN(131,"Account Details"),nf(),ya(132,"div",8)(133,"div",9)(134,"mat-label",10),FN(135,"Username "),nf()(),ya(136,"div",11)(137,"mat-form-field",12),cD(138,"input",13),nf()()(),ya(139,"div",8)(140,"div",9)(141,"mat-label",10),FN(142,"Email"),nf()(),ya(143,"div",11)(144,"mat-form-field",12),cD(145,"input",15),ya(146,"span",16),FN(147,"@exmaple.com"),nf()()()(),ya(148,"div",8)(149,"div",9)(150,"mat-label",10),FN(151,"Password "),nf()(),ya(152,"div",11)(153,"mat-form-field",12),cD(154,"input",33),ya(155,"button",34),mD("click",function(){return r.hide=!r.hide}),ya(156,"mat-icon",35),FN(157),nf()()()()()(),ya(158,"mat-card-content",36)(159,"h4",32),FN(160,"Personal Info"),nf(),ya(161,"div",8)(162,"div",9)(163,"mat-label",10),FN(164,"Full Name "),nf()(),ya(165,"div",11)(166,"mat-form-field",12),cD(167,"input",13),nf()()(),ya(168,"div",8)(169,"div",9)(170,"mat-label",10),FN(171,"Country "),nf()(),ya(172,"div",11)(173,"mat-form-field",12)(174,"mat-select",37),cD(175,"mat-option",37),ya(176,"mat-option",38),FN(177,"India"),nf(),ya(178,"mat-option",39),FN(179,"Africa"),nf(),ya(180,"mat-option",40),FN(181,"United Kingdom"),nf()()()()(),ya(182,"div",8)(183,"div",9)(184,"mat-label",10),FN(185,"Birth Date "),nf()(),ya(186,"div",11)(187,"mat-form-field",12),cD(188,"input",41)(189,"mat-datepicker-toggle",42)(190,"mat-datepicker",null,0),nf()()(),ya(192,"div",8)(193,"div",9)(194,"mat-label",10),FN(195,"Phone no "),nf()(),ya(196,"div",11)(197,"mat-form-field",12),cD(198,"input",43),nf()()(),ya(199,"div",19)(200,"div",11)(201,"button",20),FN(202,"Submit"),nf(),ya(203,"button",44),FN(204," Cancel "),nf()()()()()(),ya(205,"div",21)(206,"pre"),FN(207,"          "),cD(208,"code",22),FN(209,`
        `),nf()(),ya(210,"div",23)(211,"pre"),FN(212,"          "),cD(213,"code",24),FN(214,`
        `),nf()()()(),ya(215,"div",4)(216,"app-code-view",5)(217,"h4",6),FN(218,"Form Label Alignment"),nf(),ya(219,"div",7)(220,"mat-card",31)(221,"mat-card-content")(222,"h4",32),FN(223,"Account Details"),nf(),ya(224,"div",8)(225,"div",45)(226,"mat-label",10),FN(227,"Username "),nf()(),ya(228,"div",11)(229,"mat-form-field",12),cD(230,"input",13),nf()()(),ya(231,"div",8)(232,"div",45)(233,"mat-label",10),FN(234,"Email"),nf()(),ya(235,"div",11)(236,"mat-form-field",12),cD(237,"input",15),ya(238,"span",16),FN(239,"@exmaple.com"),nf()()()(),ya(240,"div",8)(241,"div",45)(242,"mat-label",10),FN(243,"Password "),nf()(),ya(244,"div",11)(245,"mat-form-field",12),cD(246,"input",33),ya(247,"button",34),mD("click",function(){return r.alignhide=!r.alignhide}),ya(248,"mat-icon",35),FN(249),nf()()()()()(),ya(250,"mat-card-content",36)(251,"h4",32),FN(252,"Personal Info"),nf(),ya(253,"div",8)(254,"div",45)(255,"mat-label",10),FN(256,"Full Name "),nf()(),ya(257,"div",11)(258,"mat-form-field",12),cD(259,"input",13),nf()()(),ya(260,"div",8)(261,"div",45)(262,"mat-label",10),FN(263,"Country "),nf()(),ya(264,"div",11)(265,"mat-form-field",12)(266,"mat-select",37),cD(267,"mat-option",37),ya(268,"mat-option",38),FN(269,"India"),nf(),ya(270,"mat-option",39),FN(271,"Africa"),nf(),ya(272,"mat-option",40),FN(273,"United Kingdom"),nf()()()()(),ya(274,"div",8)(275,"div",45)(276,"mat-label",10),FN(277,"Birth Date "),nf()(),ya(278,"div",11)(279,"mat-form-field",12),cD(280,"input",41)(281,"mat-datepicker-toggle",42)(282,"mat-datepicker",null,1),nf()()(),ya(284,"div",8)(285,"div",45)(286,"mat-label",10),FN(287,"Phone no "),nf()(),ya(288,"div",11)(289,"mat-form-field",12),cD(290,"input",43),nf()()(),ya(291,"div",19)(292,"div",11)(293,"button",20),FN(294,"Submit"),nf(),ya(295,"button",44),FN(296," Cancel "),nf()()()()()(),ya(297,"div",21)(298,"pre"),FN(299,"          "),cD(300,"code",22),FN(301,`
        `),nf()(),ya(302,"div",23)(303,"pre"),FN(304,"          "),cD(305,"code",24),FN(306,`
        `),nf()()()()(),ya(307,"h4",46),FN(308,"Collapsible Section"),nf(),ya(309,"app-code-view")(310,"div",7)(311,"mat-accordion")(312,"mat-expansion-panel",47),mD("opened",function(){return r.panelOpenState=true})("closed",function(){return r.panelOpenState=false}),ya(313,"mat-expansion-panel-header")(314,"mat-panel-title",48),FN(315,"Delivery Address "),nf()(),ya(316,"div",3)(317,"div",49)(318,"div",8)(319,"div",9)(320,"mat-label",10),FN(321,"Full Name "),nf()(),ya(322,"div",11)(323,"mat-form-field",12),cD(324,"input",13),nf()()(),ya(325,"div",8)(326,"div",9)(327,"mat-label",10),FN(328,"Address "),nf()(),ya(329,"div",11)(330,"mat-form-field",12),cD(331,"input",50),nf()()(),ya(332,"div",8)(333,"div",9)(334,"mat-label",10),FN(335,"City "),nf()(),ya(336,"div",11)(337,"mat-form-field",12),cD(338,"input",51),nf()()(),ya(339,"div",8)(340,"div",9)(341,"mat-label",10),FN(342,"Address Type "),nf()(),ya(343,"div",11)(344,"mat-radio-group",52)(345,"mat-radio-button",53),FN(346,"Home (All day delivery)"),nf(),ya(347,"mat-radio-button",54),FN(348,"Office (Delivery between 10 AM - 5 PM)"),nf()()()()(),ya(349,"div",49)(350,"div",8)(351,"div",9)(352,"mat-label",10),FN(353,"Phone "),nf()(),ya(354,"div",11)(355,"mat-form-field",12),cD(356,"input",55),nf()()(),ya(357,"div",8)(358,"div",9)(359,"mat-label",10),FN(360,"Pincode "),nf()(),ya(361,"div",11)(362,"mat-form-field",12),cD(363,"input",56),nf()()(),ya(364,"div",8)(365,"div",9)(366,"mat-label",10),FN(367,"Landmark "),nf()(),ya(368,"div",11)(369,"mat-form-field",12),cD(370,"input",57),nf()()()()(),ya(371,"mat-action-row")(372,"button",58),mD("click",function(){return r.nextStep()}),FN(373,"Next"),nf()()(),ya(374,"mat-expansion-panel",47),mD("opened",function(){return r.panelOpenState=true})("closed",function(){return r.panelOpenState=false}),ya(375,"mat-expansion-panel-header")(376,"mat-panel-title",48),FN(377,"Delivery Options "),nf()(),ya(378,"mat-radio-group",52)(379,"mat-radio-button",53),FN(380,"Standard 3-5 Days"),nf(),ya(381,"mat-radio-button",54),FN(382,"Express"),nf(),ya(383,"mat-radio-button",59),FN(384,"Overnight"),nf()(),ya(385,"mat-action-row")(386,"button",60),mD("click",function(){return r.prevStep()}),FN(387," Previous "),nf(),ya(388,"button",58),mD("click",function(){return r.nextStep()}),FN(389,"Next"),nf()()(),ya(390,"mat-expansion-panel",47),mD("opened",function(){return r.panelOpenState=true})("closed",function(){return r.panelOpenState=false}),ya(391,"mat-expansion-panel-header")(392,"mat-panel-title",48),FN(393,"Payment Method "),nf()(),ya(394,"mat-radio-group",52)(395,"mat-radio-button",53),FN(396,"Credit/Debit/ATM Card "),nf(),ya(397,"mat-radio-button",54),FN(398,"Cash on Delivery"),nf()(),ya(399,"div",61)(400,"div",62)(401,"mat-label",63),FN(402,"Card Number"),nf(),ya(403,"mat-form-field",64),cD(404,"input",65),nf(),ya(405,"div",61)(406,"div",49)(407,"mat-label",63),FN(408,"Name"),nf(),ya(409,"mat-form-field",64),cD(410,"input",66),nf()(),ya(411,"div",67)(412,"mat-label",63),FN(413,"Exp. Date"),nf(),ya(414,"mat-form-field",64),cD(415,"input",68),nf()(),ya(416,"div",67)(417,"mat-label",63),FN(418,"CCV Code"),nf(),ya(419,"mat-form-field",64),cD(420,"input",69),ya(421,"mat-icon",70),cD(422,"i-tabler",71),nf()()()()()(),ya(423,"mat-action-row")(424,"button",60),mD("click",function(){return r.prevStep()}),FN(425," Previous "),nf(),ya(426,"button",58),mD("click",function(){return r.nextStep()}),FN(427,"End"),nf()()()()(),ya(428,"div",21)(429,"pre"),FN(430,"      "),cD(431,"code",22),FN(432,`
    `),nf()(),ya(433,"div",23)(434,"pre"),FN(435,"      "),cD(436,"code",24),FN(437,`
    `),nf()()(),ya(438,"h4",46),FN(439,"Form with Tabs"),nf(),ya(440,"app-code-view")(441,"div",7)(442,"mat-tab-group",72)(443,"mat-tab",73)(444,"mat-card-content")(445,"div",3)(446,"div",4)(447,"div",8)(448,"div",9)(449,"mat-label",10),FN(450,"First Name "),nf()(),ya(451,"div",11)(452,"mat-form-field",12),cD(453,"input",74),nf()()(),ya(454,"div",8)(455,"div",9)(456,"mat-label",10),FN(457,"Country "),nf()(),ya(458,"div",11)(459,"mat-form-field",12)(460,"mat-select",38),cD(461,"mat-option",38),ya(462,"mat-option",75),FN(463,"India"),nf(),ya(464,"mat-option",76),FN(465,"France"),nf(),ya(466,"mat-option",77),FN(467,"Africa"),nf()()()()(),ya(468,"div",8)(469,"div",9)(470,"mat-label",10),FN(471,"Birth Date "),nf()(),ya(472,"div",11)(473,"mat-form-field",12),cD(474,"input",41)(475,"mat-datepicker-toggle",42)(476,"mat-datepicker",null,2),nf()()()(),ya(478,"div",4)(479,"div",8)(480,"div",9)(481,"mat-label",10),FN(482,"Last Name "),nf()(),ya(483,"div",11)(484,"mat-form-field",12),cD(485,"input",78),nf()()(),ya(486,"div",8)(487,"div",9)(488,"mat-label",10),FN(489,"Language "),nf()(),ya(490,"div",11)(491,"mat-form-field",12)(492,"mat-select",79)(493,"mat-option",79),FN(494,"English"),nf(),ya(495,"mat-option",76),FN(496,"French"),nf()()()()(),ya(497,"div",8)(498,"div",9)(499,"mat-label",10),FN(500,"Phone no "),nf()(),ya(501,"div",11)(502,"mat-form-field",12),cD(503,"input",80),nf()()()()(),ya(504,"div",81)(505,"button",20),FN(506,"Submit"),nf(),ya(507,"button",44),FN(508," Cancel "),nf()()()(),ya(509,"mat-tab",82)(510,"mat-card-content")(511,"div",3)(512,"div",4)(513,"div",8)(514,"div",9)(515,"mat-label",10),FN(516,"Username "),nf()(),ya(517,"div",11)(518,"mat-form-field",12),cD(519,"input",83),nf()()(),ya(520,"div",8)(521,"div",9)(522,"mat-label",10),FN(523,"Password "),nf()(),ya(524,"div",11)(525,"mat-form-field",12),cD(526,"input",33),ya(527,"button",34),mD("click",function(){return r.hide2=!r.hide2}),ya(528,"mat-icon",35),FN(529),nf()()()()()(),ya(530,"div",4)(531,"div",8)(532,"div",9)(533,"mat-label",10),FN(534,"Email "),nf()(),ya(535,"div",11)(536,"mat-form-field",12),cD(537,"input",84),ya(538,"span",16),FN(539,"@exmaple.com"),nf()()()(),ya(540,"div",8)(541,"div",9)(542,"mat-label",10),FN(543,"Confirm "),nf()(),ya(544,"div",11)(545,"mat-form-field",12),cD(546,"input",33),ya(547,"button",34),mD("click",function(){return r.conhide=!r.conhide}),ya(548,"mat-icon",35),FN(549),nf()()()()()()(),ya(550,"div",81)(551,"button",20),FN(552,"Submit"),nf(),ya(553,"button",44),FN(554," Cancel "),nf()()()(),ya(555,"mat-tab",85)(556,"mat-card-content")(557,"div",3)(558,"div",4)(559,"div",8)(560,"div",9)(561,"mat-label",10),FN(562,"Twitter "),nf()(),ya(563,"div",11)(564,"mat-form-field",12),cD(565,"input",86),nf()()()(),ya(566,"div",4)(567,"div",8)(568,"div",9)(569,"mat-label",10),FN(570,"Facebook "),nf()(),ya(571,"div",11)(572,"mat-form-field",12),cD(573,"input",87),nf()()()(),ya(574,"div",4)(575,"div",8)(576,"div",9)(577,"mat-label",10),FN(578,"Google "),nf()(),ya(579,"div",11)(580,"mat-form-field",12),cD(581,"input",88),nf()()()(),ya(582,"div",4)(583,"div",8)(584,"div",9)(585,"mat-label",10),FN(586,"Linkedin "),nf()(),ya(587,"div",11)(588,"mat-form-field",12),cD(589,"input",89),nf()()()(),ya(590,"div",4)(591,"div",8)(592,"div",9)(593,"mat-label",10),FN(594,"Instagram "),nf()(),ya(595,"div",11)(596,"mat-form-field",12),cD(597,"input",90),nf()()()(),ya(598,"div",4)(599,"div",8)(600,"div",9)(601,"mat-label",10),FN(602,"Quora "),nf()(),ya(603,"div",11)(604,"mat-form-field",12),cD(605,"input",91),nf()()()()(),ya(606,"div",81)(607,"button",20),FN(608,"Submit"),nf(),ya(609,"button",44),FN(610," Cancel "),nf()()()()()(),ya(611,"div",21)(612,"pre"),FN(613,"      "),cD(614,"code",22),FN(615,`
    `),nf()(),ya(616,"div",23)(617,"pre"),FN(618,"      "),cD(619,"code",24),FN(620,`
    `),nf()()()),U&2){let v=dN(191),a=dN(283),o=dN(477);sS(2),aD("isTitle",true),sS(49),aD("highlight",r.codeForBasicLayout),sS(5),aD("highlightAuto",r.codeForBasicLayoutTs),sS(3),aD("isTitle",true),sS(57),aD("highlight",r.codeForBasicwithIcons),sS(5),aD("highlightAuto",r.codeForBasicwithIconsTs),sS(3),aD("isTitle",true),sS(30),aD("type",r.hide?"password":"text"),sS(),sD("aria-label","Hide password")("aria-pressed",r.hide),sS(2),VD(r.hide?"visibility_off":"visibility"),sS(31),aD("matDatepicker",v),sS(),aD("for",v),sS(19),aD("highlight",r.codeForFormSeparator),sS(5),aD("highlightAuto",r.codeForFormSeparatorTs),sS(3),aD("isTitle",true),sS(30),aD("type",r.alignhide?"password":"text"),sS(),sD("aria-label","Hide password")("aria-pressed",r.alignhide),sS(2),VD(r.alignhide?"visibility_off":"visibility"),sS(31),aD("matDatepicker",a),sS(),aD("for",a),sS(19),aD("highlight",r.codeForFormLabelAlign),sS(5),aD("highlightAuto",r.codeForFormLabelAlignTs),sS(7),aD("expanded",r.step===0),sS(62),aD("expanded",r.step===1),sS(16),aD("expanded",r.step===2),sS(41),aD("highlight",r.codeForCollpaseForm),sS(5),aD("highlightAuto",r.codeForCollpaseFormTs),sS(38),aD("matDatepicker",o),sS(),aD("for",o),sS(51),aD("type",r.hide2?"password":"text"),sS(),sD("aria-label","Hide password")("aria-pressed",r.hide2),sS(2),VD(r.hide2?"visibility_off":"visibility"),sS(17),aD("type",r.hide?"password":"text"),sS(),sD("aria-label","Hide password")("aria-pressed",r.conhide),sS(2),VD(r.conhide?"visibility_off":"visibility"),sS(65),aD("highlight",r.codeForFormwithTabs),sS(5),aD("highlightAuto",r.codeForFormwithTabsTs);}},dependencies:[Eg,An$1,Ld,La,go$1,Oa,tr,gd,_d,Jp,Mo$1,ja$1,fb,Eb,Db,Vn$1,zt,zn$1,Kt,Hn$1,wn$1,Xa,Kf,Ad,ka,S,$t,eg,Na,ya$1,_,le,oe,he],encapsulation:2});}}return O})();var wi=`   import { Component } from '@angular/core';
import {
  FormBuilder,
  FormsModule,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { MaterialModule } from '../../../material.module';


@Component({
  selector: 'app-form-wizard',
  imports: [
    MaterialModule,
    FormsModule,
    ReactiveFormsModule,
  ],
  templateUrl: './form-wizard.component.html',
})
export class AppFormWizardComponent {
  firstFormGroup = this._formBuilder.group({
    firstCtrl: ['', Validators.required],
  });
  secondFormGroup = this._formBuilder.group({
    secondCtrl: ['', Validators.required],
  });

  constructor(private _formBuilder: FormBuilder) {}

}
 
`;var Io=`    <mat-stepper #stepper>
      <mat-step [stepControl]="firstFormGroup">
        <form class="mt-6" [formGroup]="firstFormGroup">
          <ng-template matStepLabel>Account</ng-template>
          <div>
            <!-- input -->
            <mat-label class="text-sm font-semibold block mb-2">Name </mat-label>
            <mat-form-field appearance="outline" class="w-full">
              <input matInput formControlName="firstCtrl" required />
            </mat-form-field>
            <!-- input -->
            <mat-label class="text-sm font-semibold block mb-2">Email </mat-label>
            <mat-form-field appearance="outline" class="w-full">
              <input
                matInput
                formControlName="firstCtrl"
                required
                type="email"
              />
            </mat-form-field>
            <!-- input -->
            <mat-label class="text-sm font-semibold block mb-2"
              >Password
            </mat-label>
            <mat-form-field appearance="outline" class="w-full">
              <input
                matInput
                formControlName="firstCtrl"
                required
                type="password"
              />
            </mat-form-field>
          </div>
          <div class="text-right rtl:text-left">
            <button mat-flat-button matStepperNext>Next</button>
          </div>
        </form>
      </mat-step>
      <mat-step [stepControl]="secondFormGroup">
        <form class="mt-6" [formGroup]="secondFormGroup">
          <ng-template matStepLabel>Profile</ng-template>
          <div>
            <!-- input -->
            <mat-label class="text-sm font-semibold block mb-2"
              >First Name
            </mat-label>
            <mat-form-field appearance="outline" class="w-full">
              <input matInput formControlName="secondCtrl" required />
            </mat-form-field>
            <!-- input -->
            <mat-label class="text-sm font-semibold block mb-2"
              >Last Name
            </mat-label>
            <mat-form-field appearance="outline" class="w-full">
              <input matInput formControlName="secondCtrl" required />
            </mat-form-field>
            <!-- input -->
            <mat-label class="text-sm font-semibold block mb-2"
              >Address
            </mat-label>
            <mat-form-field appearance="outline" class="w-full">
              <textarea
                rows="5"
                matInput
                formControlName="secondCtrl"
                required
              ></textarea>
            </mat-form-field>
          </div>
          <div class="flex items-center justify-between">
            <button
              mat-flat-button
              class="bg-error text-white!"
              matStepperPrevious
            >
              Back
            </button>
            <button mat-flat-button matStepperNext>Next</button>
          </div>
        </form>
      </mat-step>
      <mat-step>
        <ng-template matStepLabel>Finish</ng-template>
        <h4 class="mat-headline-6 mt-6">Terms and condition</h4>
        <p class="mt-2 text-sm">
          Sard about this site or you have been to it, but you cannot figure out
          what it is or what it can do. MTA web directory isSard about this site
          or you have been to it, but you cannot figure out what it is or what
          it can do. MTA web directory is
        </p>
        <mat-checkbox checked color="primary">Agree with terms?</mat-checkbox>
        <div class="flex justify-between mt-4">
          <button
            mat-flat-button
            class="bg-error text-white!"
            matStepperPrevious
          >
            Back
          </button>
          <button mat-flat-button (click)="stepper.reset()">Finish</button>
        </div>
      </mat-step>
    </mat-stepper>
`,Mo=`    <mat-stepper orientation="vertical" #stepper>
      <mat-step [stepControl]="firstFormGroup">
        <form class="mt-6" [formGroup]="firstFormGroup">
          <ng-template matStepLabel>Account</ng-template>
          <div>
            <!-- input -->
            <mat-label class="text-sm font-semibold block mb-2">Name </mat-label>
            <mat-form-field appearance="outline" class="w-full">
              <input matInput formControlName="firstCtrl" required />
            </mat-form-field>
            <!-- input -->
            <mat-label class="text-sm font-semibold block mb-2">Email </mat-label>
            <mat-form-field appearance="outline" class="w-full">
              <input
                matInput
                formControlName="firstCtrl"
                required
                type="email"
              />
            </mat-form-field>
            <!-- input -->
            <mat-label class="text-sm font-semibold block mb-2"
              >Password
            </mat-label>
            <mat-form-field appearance="outline" class="w-full">
              <input
                matInput
                formControlName="firstCtrl"
                required
                type="password"
              />
            </mat-form-field>
          </div>
          <div class="text-right rtl:text-left">
            <button mat-flat-button matStepperNext>Next</button>
          </div>
        </form>
      </mat-step>
      <mat-step [stepControl]="secondFormGroup">
        <form class="mt-6" [formGroup]="secondFormGroup">
          <ng-template matStepLabel>Profile</ng-template>
          <div>
            <!-- input -->
            <mat-label class="text-sm font-semibold block mb-2"
              >First Name
            </mat-label>
            <mat-form-field appearance="outline" class="w-full">
              <input matInput formControlName="secondCtrl" required />
            </mat-form-field>
            <!-- input -->
            <mat-label class="text-sm font-semibold block mb-2"
              >Last Name
            </mat-label>
            <mat-form-field appearance="outline" class="w-full">
              <input matInput formControlName="secondCtrl" required />
            </mat-form-field>
            <!-- input -->
            <mat-label class="text-sm font-semibold block mb-2"
              >Address
            </mat-label>
            <mat-form-field appearance="outline" class="w-full">
              <textarea
                rows="5"
                matInput
                formControlName="secondCtrl"
                required
              ></textarea>
            </mat-form-field>
          </div>
          <div class="flex items-center justify-between">
            <button
              mat-flat-button
              class="bg-error text-white!"
              matStepperPrevious
            >
              Back
            </button>
            <button mat-flat-button matStepperNext>Next</button>
          </div>
        </form>
      </mat-step>
      <mat-step>
        <ng-template matStepLabel>Finish</ng-template>
        <h4 class="mat-headline-6 mt-6">Terms and condition</h4>
        <p class="mt-2 text-sm">
          Sard about this site or you have been to it, but you cannot figure out
          what it is or what it can do. MTA web directory isSard about this site
          or you have been to it, but you cannot figure out what it is or what
          it can do. MTA web directory is
        </p>
        <mat-checkbox checked color="primary">Agree with terms?</mat-checkbox>
        <div class="flex justify-between mt-4">
          <button
            mat-flat-button
            class="bg-error text-white!"
            matStepperPrevious
          >
            Back
          </button>
          <button mat-flat-button (click)="stepper.reset()">Finish</button>
        </div>
      </mat-step>
    </mat-stepper>
`;function el(O,ge){O&1&&FN(0,"Account");}function tl(O,ge){O&1&&FN(0,"Profile");}function al(O,ge){O&1&&FN(0,"Finish");}function il(O,ge){O&1&&FN(0,"Account");}function rl(O,ge){O&1&&FN(0,"Profile");}function nl(O,ge){O&1&&FN(0,"Finish");}var wo=(()=>{class O{constructor(E){this._formBuilder=E,this.firstFormGroup=this._formBuilder.group({firstCtrl:["",$e.required]}),this.secondFormGroup=this._formBuilder.group({secondCtrl:["",$e.required]}),this.codeForFormWizard=Io,this.codeForFormWizardTs=wi,this.codeForVerticalFormWizard=Mo,this.codeForVerticalFormWizardTs=wi;}static{this.\u0275fac=function(U){return new(U||O)(W(Wl))};}static{this.\u0275cmp=$_({type:O,selectors:[["app-form-wizard"]],decls:139,vars:14,consts:[["stepper",""],[1,"flex","flex-col","gap-6"],[3,"isTitle"],["Ctitle",""],["output",""],[3,"stepControl"],[1,"mt-6",3,"formGroup"],["matStepLabel",""],[1,"text-sm","font-semibold","block","mb-2"],["appearance","outline",1,"w-full"],["matInput","","formControlName","firstCtrl","required",""],["matInput","","formControlName","firstCtrl","required","","type","email"],["matInput","","formControlName","firstCtrl","required","","type","password"],[1,"text-right","rtl:text-left"],["mat-flat-button","","matStepperNext",""],["matInput","","formControlName","secondCtrl","required",""],["rows","5","matInput","","formControlName","secondCtrl","required",""],[1,"flex","items-center","justify-between"],["mat-flat-button","","matStepperPrevious","",1,"bg-error","text-white!"],[1,"mat-headline-6","mt-6"],[1,"mt-2","text-sm"],["checked","","color","primary"],[1,"flex","justify-between","mt-4"],["mat-flat-button","",3,"click"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["orientation","vertical"]],template:function(U,r){if(U&1){let v=QM();ya(0,"div",1)(1,"app-code-view",2)(2,"h4",3),FN(3,"Form Wizard"),nf(),ya(4,"div",4)(5,"mat-stepper",null,0)(7,"mat-step",5)(8,"form",6),Yv(9,el,1,0,"ng-template",7),ya(10,"div")(11,"mat-label",8),FN(12,"Name "),nf(),ya(13,"mat-form-field",9),cD(14,"input",10),t_(),nf(),ya(15,"mat-label",8),FN(16,"Email "),nf(),ya(17,"mat-form-field",9),cD(18,"input",11),t_(),nf(),ya(19,"mat-label",8),FN(20,"Password "),nf(),ya(21,"mat-form-field",9),cD(22,"input",12),t_(),nf()(),ya(23,"div",13)(24,"button",14),FN(25,"Next"),nf()()()(),ya(26,"mat-step",5)(27,"form",6),Yv(28,tl,1,0,"ng-template",7),ya(29,"div")(30,"mat-label",8),FN(31,"First Name "),nf(),ya(32,"mat-form-field",9),cD(33,"input",15),t_(),nf(),ya(34,"mat-label",8),FN(35,"Last Name "),nf(),ya(36,"mat-form-field",9),cD(37,"input",15),t_(),nf(),ya(38,"mat-label",8),FN(39,"Address "),nf(),ya(40,"mat-form-field",9),cD(41,"textarea",16),t_(),nf()(),ya(42,"div",17)(43,"button",18),FN(44," Back "),nf(),ya(45,"button",14),FN(46,"Next"),nf()()()(),ya(47,"mat-step"),Yv(48,al,1,0,"ng-template",7),ya(49,"h4",19),FN(50,"Terms and condition"),nf(),ya(51,"p",20),FN(52," Sard about this site or you have been to it, but you cannot figure out what it is or what it can do. MTA web directory isSard about this site or you have been to it, but you cannot figure out what it is or what it can do. MTA web directory is "),nf(),ya(53,"mat-checkbox",21),FN(54,"Agree with terms?"),nf(),ya(55,"div",22)(56,"button",18),FN(57," Back "),nf(),ya(58,"button",23),mD("click",function(){kh(v);let o=dN(6);return Ph$1(o.reset())}),FN(59,"Finish"),nf()()()()(),ya(60,"div",24)(61,"pre"),FN(62,"      "),cD(63,"code",25),FN(64,`
    `),nf()(),ya(65,"div",26)(66,"pre"),FN(67,"      "),cD(68,"code",27),FN(69,`
    `),nf()()(),ya(70,"app-code-view",2)(71,"h4",3),FN(72,"Vertical"),nf(),ya(73,"div",4)(74,"mat-stepper",28,0)(76,"mat-step",5)(77,"form",6),Yv(78,il,1,0,"ng-template",7),ya(79,"div")(80,"mat-label",8),FN(81,"Name "),nf(),ya(82,"mat-form-field",9),cD(83,"input",10),t_(),nf(),ya(84,"mat-label",8),FN(85,"Email "),nf(),ya(86,"mat-form-field",9),cD(87,"input",11),t_(),nf(),ya(88,"mat-label",8),FN(89,"Password "),nf(),ya(90,"mat-form-field",9),cD(91,"input",12),t_(),nf()(),ya(92,"div",13)(93,"button",14),FN(94,"Next"),nf()()()(),ya(95,"mat-step",5)(96,"form",6),Yv(97,rl,1,0,"ng-template",7),ya(98,"div")(99,"mat-label",8),FN(100,"First Name "),nf(),ya(101,"mat-form-field",9),cD(102,"input",15),t_(),nf(),ya(103,"mat-label",8),FN(104,"Last Name "),nf(),ya(105,"mat-form-field",9),cD(106,"input",15),t_(),nf(),ya(107,"mat-label",8),FN(108,"Address "),nf(),ya(109,"mat-form-field",9),cD(110,"textarea",16),t_(),nf()(),ya(111,"div",17)(112,"button",18),FN(113," Back "),nf(),ya(114,"button",14),FN(115,"Next"),nf()()()(),ya(116,"mat-step"),Yv(117,nl,1,0,"ng-template",7),ya(118,"h4",19),FN(119,"Terms and condition"),nf(),ya(120,"p",20),FN(121," Sard about this site or you have been to it, but you cannot figure out what it is or what it can do. MTA web directory isSard about this site or you have been to it, but you cannot figure out what it is or what it can do. MTA web directory is "),nf(),ya(122,"mat-checkbox",21),FN(123,"Agree with terms?"),nf(),ya(124,"div",22)(125,"button",18),FN(126," Back "),nf(),ya(127,"button",23),mD("click",function(){kh(v);let o=dN(6);return Ph$1(o.reset())}),FN(128,"Finish"),nf()()()()(),ya(129,"div",24)(130,"pre"),FN(131,"      "),cD(132,"code",25),FN(133,`
    `),nf()(),ya(134,"div",26)(135,"pre"),FN(136,"      "),cD(137,"code",27),FN(138,`
    `),nf()()()();}U&2&&(sS(),aD("isTitle",true),sS(6),aD("stepControl",r.firstFormGroup),sS(),aD("formGroup",r.firstFormGroup),sS(6),r_(),sS(4),r_(),sS(4),r_(),sS(4),aD("stepControl",r.secondFormGroup),sS(),aD("formGroup",r.secondFormGroup),sS(6),r_(),sS(4),r_(),sS(4),r_(),sS(22),aD("highlight",r.codeForFormWizard),sS(5),aD("highlightAuto",r.codeForFormWizardTs),sS(2),aD("isTitle",true),sS(6),aD("stepControl",r.firstFormGroup),sS(),aD("formGroup",r.firstFormGroup),sS(6),r_(),sS(4),r_(),sS(4),r_(),sS(4),aD("stepControl",r.secondFormGroup),sS(),aD("formGroup",r.secondFormGroup),sS(6),r_(),sS(4),r_(),sS(4),r_(),sS(22),aD("highlight",r.codeForVerticalFormWizard),sS(5),aD("highlightAuto",r.codeForVerticalFormWizardTs));},dependencies:[Eg,nn$1,Oa,tr,Jp,hl,gn$1,pl,mp,hp,Kf,Vh,Oh,jo$1,Dh,Sh,ra,Ph,Ut,Ll,_,le,oe,he],encapsulation:2});}}return O})();var ko=(()=>{class O{constructor(E){this.toastr=E;}showSuccess(){this.toastr.success("You are awesome!","Success!");}showError(){this.toastr.error("This is not good!","Oops!");}showWarning(){this.toastr.warning("You are being warned.","Alert!");}showInfo(){this.toastr.info("Just some information for you.");}static{this.\u0275fac=function(U){return new(U||O)(W(Ht$1))};}static{this.\u0275cmp=$_({type:O,selectors:[["app-form-toastr"]],features:[qN([Ht$1])],decls:37,vars:0,consts:[[1,"grid","grid-cols-12","gap-6"],[1,"col-span-12","sm:col-span-6"],[1,"cardWithShadow","mb-0!"],[1,"mb-3!"],["mat-flat-button","",1,"bg-success","text-white!",3,"click"],["mat-flat-button","",1,"bg-error","text-white!",3,"click"],["mat-flat-button","",1,"bg-warning","text-white!",3,"click"],["mat-flat-button","",1,"bg-secondary","text-white!",3,"click"]],template:function(U,r){U&1&&(ya(0,"div",0)(1,"div",1)(2,"mat-card",2)(3,"mat-card-content")(4,"mat-card-title"),FN(5,"Toastr Success"),nf(),ya(6,"mat-card-subtitle",3),FN(7,"This is the simple toastr with success message"),nf(),ya(8,"button",4),mD("click",function(){return r.showSuccess()}),FN(9,"Toastr Success"),nf()()()(),ya(10,"div",1)(11,"mat-card",2)(12,"mat-card-content")(13,"mat-card-title"),FN(14,"Toastr Danger"),nf(),ya(15,"mat-card-subtitle",3),FN(16,"This is the simple toastr with Danger message"),nf(),ya(17,"button",5),mD("click",function(){return r.showError()}),FN(18,"Toastr Danger"),nf()()()(),ya(19,"div",1)(20,"mat-card",2)(21,"mat-card-content")(22,"mat-card-title"),FN(23,"Toastr Warning"),nf(),ya(24,"mat-card-subtitle",3),FN(25,"This is the simple toastr with Warning message"),nf(),ya(26,"button",6),mD("click",function(){return r.showWarning()}),FN(27,"Toastr Warning"),nf()()()(),ya(28,"div",1)(29,"mat-card",2)(30,"mat-card-content")(31,"mat-card-title"),FN(32,"Toastr Accent"),nf(),ya(33,"mat-card-subtitle",3),FN(34,"This is the simple toastr with Accent message"),nf(),ya(35,"button",7),mD("click",function(){return r.showInfo()}),FN(36,"Toastr Accent"),nf()()()()());},dependencies:[Eg,Eb,Db,Sb,Mb,Kf,Xt],encapsulation:2});}}return O})();var Fo=(()=>{class O{ngOnInit(){this.editor=new $c;}ngOnDestroy(){this.editor.destroy();}constructor(){this.html="",this.toolbar=[["bold","italic"],["underline"],["ordered_list","bullet_list"],[{heading:["h1","h2","h3","h4","h5","h6"]}],["link","image"],["text_color","background_color"],["align_left","align_center","align_right","align_justify"]];}static{this.\u0275fac=function(U){return new(U||O)};}static{this.\u0275cmp=$_({type:O,selectors:[["app-form-editor"]],decls:5,vars:6,consts:[[1,"cardWithShadow"],[1,"NgxEditor__Wrapper","min-h-[300px]"],[1,"",3,"editor","toolbar"],[3,"editor","ngModel","disabled","placeholder"]],template:function(U,r){U&1&&(ya(0,"mat-card",0)(1,"mat-card-content")(2,"div",1),cD(3,"ngx-editor-menu",2)(4,"ngx-editor",3),t_(),nf()()()),U&2&&(sS(3),aD("editor",r.editor)("toolbar",r.toolbar),sS(),aD("editor",r.editor)("ngModel",r.html)("disabled",false)("placeholder","Type here..."),r_());},dependencies:[Ib,Eb,Db,vy,bg,Vh,Dh,Al],encapsulation:2});}}return O})();var Fi=F(Ao(),1),ol=["*"];function ll(O,ge){if(O&1&&cD(0,"div",4),O&2){let E=rN();_D("background-image",E.getPlaceholder());}}var Di=new E("DROPZONE_CONFIG"),Do=["error","success","sending","canceled","complete","processing","drop","dragStart","dragEnd","dragEnter","dragOver","dragLeave","thumbnail","addedFile","addedFiles","removedFile","uploadProgress","maxFilesReached","maxFilesExceeded","errorMultiple","successMultiple","sendingMultiple","canceledMultiple","completeMultiple","processingMultiple","reset","queueComplete","totalUploadProgress"],Ai=class{timeout;autoReset;errorReset;cancelReset;url;method;params;headers;init;accept;resize;fallback;renameFile;transformFile;chunksUploaded;withCredentials;previewsContainer;hiddenInputContainer;clickable;paramName;capture;maxFiles;maxFilesize;filesizeBase;acceptedFiles;forceFallback;addRemoveLinks;uploadMultiple;parallelUploads;resizeWidth;resizeHeight;resizeMethod;resizeQuality;resizeMimeType;thumbnailWidth;thumbnailHeight;thumbnailMethod;previewTemplate;autoQueue;autoProcessQueue;ignoreHiddenFiles;maxThumbnailFilesize;createImageThumbnails;chunking;chunkSize;retryChunks;forceChunking;retryChunksLimit;parallelChunkUploads;dictFileSizeUnits;dictDefaultMessage;dictFallbackMessage;dictFileTooBig;dictResponseError;dictInvalidFileType;dictRemoveFile;dictCancelUpload;dictUploadCanceled;dictFallbackText;dictMaxFilesExceeded;dictRemoveFileConfirmation;dictCancelUploadConfirmation;constructor(ge={}){this.assign(ge);}assign(ge={},E){E=E||this;for(let U in ge)ge[U]!=null&&!Array.isArray(ge[U])&&typeof ge[U]=="object"&&!(ge[U]instanceof HTMLElement)?(E[U]={},this.assign(ge[U],E[U])):E[U]=ge[U];}},ci=(()=>{class O{zone;renderer;elementRef;differs;platformId;defaults;instance;configDiff=null;disabled=false;config;DZ_INIT=new jt;DZ_ERROR=new jt;DZ_SUCCESS=new jt;DZ_SENDING=new jt;DZ_CANCELED=new jt;DZ_COMPLETE=new jt;DZ_PROCESSING=new jt;DZ_DROP=new jt;DZ_DRAGSTART=new jt;DZ_DRAGEND=new jt;DZ_DRAGENTER=new jt;DZ_DRAGOVER=new jt;DZ_DRAGLEAVE=new jt;DZ_THUMBNAIL=new jt;DZ_ADDEDFILE=new jt;DZ_ADDEDFILES=new jt;DZ_REMOVEDFILE=new jt;DZ_UPLOADPROGRESS=new jt;DZ_MAXFILESREACHED=new jt;DZ_MAXFILESEXCEEDED=new jt;DZ_ERRORMULTIPLE=new jt;DZ_SUCCESSMULTIPLE=new jt;DZ_SENDINGMULTIPLE=new jt;DZ_CANCELEDMULTIPLE=new jt;DZ_COMPLETEMULTIPLE=new jt;DZ_PROCESSINGMULTIPLE=new jt;DZ_RESET=new jt;DZ_QUEUECOMPLETE=new jt;DZ_TOTALUPLOADPROGRESS=new jt;constructor(E,U,r,v,a,o){this.zone=E,this.renderer=U,this.elementRef=r,this.differs=v,this.platformId=a,this.defaults=o;let s=Fi.Dropzone;s.autoDiscover=false;}ngOnInit(){if(!LG(this.platformId))return;let E=new Ai(this.defaults);E.assign(this.config),this.renderer.addClass(this.elementRef.nativeElement,E.maxFiles===1?"dz-single":"dz-multiple"),this.renderer.removeClass(this.elementRef.nativeElement,E.maxFiles===1?"dz-multiple":"dz-single"),Object.keys(E).forEach(U=>E[U]===void 0&&delete E[U]),this.zone.runOutsideAngular(()=>{this.instance=new Fi.Dropzone(this.elementRef.nativeElement,E);}),this.disabled&&this.instance.disable(),this.DZ_INIT.observers.length&&this.zone.run(()=>{this.DZ_INIT.emit(this.instance);}),this.instance.on("success",()=>{E.autoReset!=null&&setTimeout(()=>this.reset(),E.autoReset);}),this.instance.on("error",()=>{E.errorReset!=null&&setTimeout(()=>this.reset(),E.errorReset);}),this.instance.on("canceled",()=>{E.cancelReset!=null&&setTimeout(()=>this.reset(),E.cancelReset);}),Do.forEach(U=>{this.instance.on(U.toLowerCase(),(...r)=>{r=r.length===1?r[0]:r;let v=`DZ_${U.toUpperCase()}`,a=this[v];a.observers.length>0&&this.zone.run(()=>{a.emit(r);});});}),this.configDiff||(this.configDiff=this.differs.find(this.config||{}).create(),this.configDiff.diff(this.config||{}));}ngOnDestroy(){this.instance&&(this.zone.runOutsideAngular(()=>{this.instance.destroy();}),this.instance=null);}ngDoCheck(){!this.disabled&&this.configDiff&&this.configDiff.diff(this.config||{})&&this.instance&&(this.ngOnDestroy(),this.ngOnInit());}ngOnChanges(E){this.instance&&E.disabled&&E.disabled.currentValue!==E.disabled.previousValue&&(E.disabled.currentValue===false?this.zone.runOutsideAngular(()=>{this.instance.enable();}):E.disabled.currentValue===true&&this.zone.runOutsideAngular(()=>{this.instance.disable();}));}dropzone(){return this.instance}reset(E){this.instance&&this.zone.runOutsideAngular(()=>{this.instance.removeAllFiles(E);});}static \u0275fac=function(U){return new(U||O)(W(z$1),W(li),W(Wt),W(ec),W(Lo$1),W(Di,8))};static \u0275dir=ar({type:O,selectors:[["","dropzone",""]],inputs:{disabled:"disabled",config:[0,"dropzone","config"]},outputs:{DZ_INIT:"init",DZ_ERROR:"error",DZ_SUCCESS:"success",DZ_SENDING:"sending",DZ_CANCELED:"canceled",DZ_COMPLETE:"complete",DZ_PROCESSING:"processing",DZ_DROP:"drop",DZ_DRAGSTART:"dragStart",DZ_DRAGEND:"dragEnd",DZ_DRAGENTER:"dragEnter",DZ_DRAGOVER:"dragOver",DZ_DRAGLEAVE:"dragLeave",DZ_THUMBNAIL:"thumbnail",DZ_ADDEDFILE:"addedFile",DZ_ADDEDFILES:"addedFiles",DZ_REMOVEDFILE:"removedFile",DZ_UPLOADPROGRESS:"uploadProgress",DZ_MAXFILESREACHED:"maxFilesReached",DZ_MAXFILESEXCEEDED:"maxFilesExceeded",DZ_ERRORMULTIPLE:"errorMultiple",DZ_SUCCESSMULTIPLE:"successMultiple",DZ_SENDINGMULTIPLE:"sendingMultiple",DZ_CANCELEDMULTIPLE:"canceledMultiple",DZ_COMPLETEMULTIPLE:"completeMultiple",DZ_PROCESSINGMULTIPLE:"processingMultiple",DZ_RESET:"reset",DZ_QUEUECOMPLETE:"queueComplete",DZ_TOTALUPLOADPROGRESS:"totalUploadProgress"},exportAs:["ngxDropzone"],standalone:false,features:[Kl]})}return O})(),pi=(()=>{class O{platformId;disabled=false;config;message="Click or drag files to upload";placeholder="";useDropzoneClass=true;DZ_INIT=new jt;DZ_ERROR=new jt;DZ_SUCCESS=new jt;DZ_SENDING=new jt;DZ_CANCELED=new jt;DZ_COMPLETE=new jt;DZ_PROCESSING=new jt;DZ_DROP=new jt;DZ_DRAGSTART=new jt;DZ_DRAGEND=new jt;DZ_DRAGENTER=new jt;DZ_DRAGOVER=new jt;DZ_DRAGLEAVE=new jt;DZ_THUMBNAIL=new jt;DZ_ADDEDFILE=new jt;DZ_ADDEDFILES=new jt;DZ_REMOVEDFILE=new jt;DZ_UPLOADPROGRESS=new jt;DZ_MAXFILESREACHED=new jt;DZ_MAXFILESEXCEEDED=new jt;DZ_ERRORMULTIPLE=new jt;DZ_SUCCESSMULTIPLE=new jt;DZ_SENDINGMULTIPLE=new jt;DZ_CANCELEDMULTIPLE=new jt;DZ_COMPLETEMULTIPLE=new jt;DZ_PROCESSINGMULTIPLE=new jt;DZ_RESET=new jt;DZ_QUEUECOMPLETE=new jt;DZ_TOTALUPLOADPROGRESS=new jt;directiveRef;constructor(E){this.platformId=E;}ngOnInit(){LG(this.platformId)&&window.setTimeout(()=>{Do.forEach(E=>{if(this.directiveRef){let U=`DZ_${E.toUpperCase()}`,r=U,v=U;this.directiveRef[r]=this[v];}});},0);}getPlaceholder(){return "url("+encodeURI(this.placeholder)+")"}static \u0275fac=function(U){return new(U||O)(W(Lo$1))};static \u0275cmp=$_({type:O,selectors:[["dropzone"]],viewQuery:function(U,r){if(U&1&&ED(ci,7),U&2){let v;cN(v=uN())&&(r.directiveRef=v.first);}},inputs:{disabled:"disabled",config:"config",message:"message",placeholder:"placeholder",useDropzoneClass:"useDropzoneClass"},outputs:{DZ_INIT:"init",DZ_ERROR:"error",DZ_SUCCESS:"success",DZ_SENDING:"sending",DZ_CANCELED:"canceled",DZ_COMPLETE:"complete",DZ_PROCESSING:"processing",DZ_DROP:"drop",DZ_DRAGSTART:"dragStart",DZ_DRAGEND:"dragEnd",DZ_DRAGENTER:"dragEnter",DZ_DRAGOVER:"dragOver",DZ_DRAGLEAVE:"dragLeave",DZ_THUMBNAIL:"thumbnail",DZ_ADDEDFILE:"addedFile",DZ_ADDEDFILES:"addedFiles",DZ_REMOVEDFILE:"removedFile",DZ_UPLOADPROGRESS:"uploadProgress",DZ_MAXFILESREACHED:"maxFilesReached",DZ_MAXFILESEXCEEDED:"maxFilesExceeded",DZ_ERRORMULTIPLE:"errorMultiple",DZ_SUCCESSMULTIPLE:"successMultiple",DZ_SENDINGMULTIPLE:"sendingMultiple",DZ_CANCELEDMULTIPLE:"canceledMultiple",DZ_COMPLETEMULTIPLE:"completeMultiple",DZ_PROCESSINGMULTIPLE:"processingMultiple",DZ_RESET:"reset",DZ_QUEUECOMPLETE:"queueComplete",DZ_TOTALUPLOADPROGRESS:"totalUploadProgress"},exportAs:["ngxDropzone"],standalone:false,ngContentSelectors:ol,decls:5,vars:10,consts:[[1,"dz-wrapper",3,"init","dropzone","disabled"],[1,"dz-message"],[1,"dz-text",3,"innerHTML"],["class","dz-image",3,"background-image",4,"ngIf"],[1,"dz-image"]],template:function(U,r){U&1&&(iN(),ya(0,"div",0),mD("init",function(a){return r.DZ_INIT.emit(a)}),ya(1,"div",1),cD(2,"div",2),Yv(3,ll,1,2,"div",3),nf(),sN(4),nf()),U&2&&(MD("dropzone",r.useDropzoneClass),aD("dropzone",r.config)("disabled",r.disabled),sS(),MD("disabled",r.disabled)("dz-placeholder",r.placeholder),sS(),aD("innerHTML",(r.config==null?null:r.config.dictDefaultMessage)||r.message,ab),sS(),aD("ngIf",r.placeholder));},dependencies:[lx,ci],styles:[`dropzone{display:block;width:100%;height:auto}dropzone.flex{display:flex;flex-direction:inherit;min-width:0;min-height:0;-webkit-box-direction:inherit;-webkit-box-orient:inherit}dropzone.flex>.dropzone.dz-wrapper{flex:1 1 auto;min-width:0;min-height:0;-webkit-box-flex:1}dropzone.flex{align-items:inherit;align-content:inherit;justify-content:inherit;-webkit-box-align:inherit;-webkit-box-pack:inherit}dropzone.flex>.dropzone.dz-wrapper.dz-single{display:flex;flex-direction:column;align-items:center;align-content:center;justify-content:center;-webkit-box-align:center;-webkit-box-direction:column;-webkit-box-orient:column;-webkit-box-pack:center}dropzone.flex>.dropzone.dz-wrapper.dz-multiple{display:flex;flex-flow:row wrap;align-items:flex-start;align-content:flex-start;justify-content:space-between;-webkit-box-align:flex-start;-webkit-box-direction:row;-webkit-box-orient:row;-webkit-box-pack:flex-start}dropzone>.dropzone.dz-wrapper{position:relative;overflow:auto;width:100%;min-height:0;max-height:100%;padding:0;border:none;color:#666;background:transparent}dropzone>.dropzone.dz-wrapper .dz-message{position:relative;display:inline-block;overflow:auto;width:calc(100% - 16px);min-width:calc(100% - 16px);min-height:40px;max-width:calc(100% - 16px);max-height:100%;margin:8px;border:2px dashed #aaa;background-color:#eee}dropzone>.dropzone.dz-wrapper .dz-message .dz-text{position:absolute;top:50%;width:100%;padding:8px 16px;text-align:center;transform:translateY(-50%)}dropzone>.dropzone.dz-wrapper .dz-message .dz-image{width:100%;height:100%;background-size:contain;background-repeat:no-repeat;background-position:50% 50%}dropzone>.dropzone.dz-wrapper .dz-message.disabled{cursor:not-allowed}dropzone>.dropzone.dz-wrapper .dz-message.disabled .dz-text{opacity:.5}dropzone>.dropzone.dz-wrapper .dz-message.dz-placeholder{border-color:rgba(#aaa,0)}dropzone>.dropzone.dz-wrapper .dz-message.dz-placeholder .dz-text{position:absolute;z-index:1;top:0;right:10%;left:10%;opacity:0;font-weight:700;background-color:rgba(#fff,.5);transform:translateY(-50%);transition:filter .25s ease-in-out,opacity .25s ease-in-out,border-color .25s ease-in-out}dropzone>.dropzone.dz-wrapper .dz-message.dz-placeholder:hover:not(.disabled){border-color:#aaa}dropzone>.dropzone.dz-wrapper .dz-message.dz-placeholder:hover:not(.disabled) .dz-text{opacity:1}dropzone>.dropzone.dz-wrapper .dz-message.dz-placeholder:hover:not(.disabled) .dz-image{-webkit-filter:blur(8px);filter:blur(8px)}dropzone>.dropzone.dz-wrapper .dz-preview{margin:8px}dropzone>.dropzone.dz-wrapper .dz-preview .dz-details{padding:24px}dropzone>.dropzone.dz-wrapper .dz-preview .dz-progress{width:80%;margin-left:-40%;border:1px solid #aaa;border-radius:4px}dropzone>.dropzone.dz-wrapper .dz-preview .dz-progress .dz-upload{background-color:#666}dropzone>.dropzone.dz-wrapper .dz-preview .dz-filename span{display:block;overflow:hidden;width:100%;max-width:100%;text-overflow:ellipsis}dropzone>.dropzone.dz-wrapper .dz-preview .dz-filename span:hover{overflow:visible;white-space:normal;word-wrap:break-word}dropzone>.dropzone.dz-wrapper.dz-single .dz-message{width:100%;height:100%}dropzone>.dropzone.dz-wrapper.dz-single.dz-started .dz-message{display:none}dropzone>.dropzone.dz-wrapper.dz-single .dz-preview{width:calc(100% - 16px);height:100%}dropzone>.dropzone.dz-wrapper.dz-single .dz-preview .dz-image{width:100%;height:100%;border-radius:0}dropzone>.dropzone.dz-wrapper.dz-single .dz-preview .dz-image img{display:block;width:100%;height:auto;margin:0}dropzone>.dropzone.dz-wrapper.dz-single .dz-error-message{top:50%;left:50%;transform:translate(-50%) translateY(100%)}dropzone>.dropzone.dz-wrapper.dz-multiple.dz-started .dz-message{display:inline-block}
`,`@-webkit-keyframes passing-through{0%{opacity:0;-webkit-transform:translateY(40px);-moz-transform:translateY(40px);-ms-transform:translateY(40px);-o-transform:translateY(40px);transform:translateY(40px)}30%,70%{opacity:1;-webkit-transform:translateY(0px);-moz-transform:translateY(0px);-ms-transform:translateY(0px);-o-transform:translateY(0px);transform:translateY(0)}to{opacity:0;-webkit-transform:translateY(-40px);-moz-transform:translateY(-40px);-ms-transform:translateY(-40px);-o-transform:translateY(-40px);transform:translateY(-40px)}}@-moz-keyframes passing-through{0%{opacity:0;-webkit-transform:translateY(40px);-moz-transform:translateY(40px);-ms-transform:translateY(40px);-o-transform:translateY(40px);transform:translateY(40px)}30%,70%{opacity:1;-webkit-transform:translateY(0px);-moz-transform:translateY(0px);-ms-transform:translateY(0px);-o-transform:translateY(0px);transform:translateY(0)}to{opacity:0;-webkit-transform:translateY(-40px);-moz-transform:translateY(-40px);-ms-transform:translateY(-40px);-o-transform:translateY(-40px);transform:translateY(-40px)}}@keyframes passing-through{0%{opacity:0;-webkit-transform:translateY(40px);-moz-transform:translateY(40px);-ms-transform:translateY(40px);-o-transform:translateY(40px);transform:translateY(40px)}30%,70%{opacity:1;-webkit-transform:translateY(0px);-moz-transform:translateY(0px);-ms-transform:translateY(0px);-o-transform:translateY(0px);transform:translateY(0)}to{opacity:0;-webkit-transform:translateY(-40px);-moz-transform:translateY(-40px);-ms-transform:translateY(-40px);-o-transform:translateY(-40px);transform:translateY(-40px)}}@-webkit-keyframes slide-in{0%{opacity:0;-webkit-transform:translateY(40px);-moz-transform:translateY(40px);-ms-transform:translateY(40px);-o-transform:translateY(40px);transform:translateY(40px)}30%{opacity:1;-webkit-transform:translateY(0px);-moz-transform:translateY(0px);-ms-transform:translateY(0px);-o-transform:translateY(0px);transform:translateY(0)}}@-moz-keyframes slide-in{0%{opacity:0;-webkit-transform:translateY(40px);-moz-transform:translateY(40px);-ms-transform:translateY(40px);-o-transform:translateY(40px);transform:translateY(40px)}30%{opacity:1;-webkit-transform:translateY(0px);-moz-transform:translateY(0px);-ms-transform:translateY(0px);-o-transform:translateY(0px);transform:translateY(0)}}@keyframes slide-in{0%{opacity:0;-webkit-transform:translateY(40px);-moz-transform:translateY(40px);-ms-transform:translateY(40px);-o-transform:translateY(40px);transform:translateY(40px)}30%{opacity:1;-webkit-transform:translateY(0px);-moz-transform:translateY(0px);-ms-transform:translateY(0px);-o-transform:translateY(0px);transform:translateY(0)}}@-webkit-keyframes pulse{0%{-webkit-transform:scale(1);-moz-transform:scale(1);-ms-transform:scale(1);-o-transform:scale(1);transform:scale(1)}10%{-webkit-transform:scale(1.1);-moz-transform:scale(1.1);-ms-transform:scale(1.1);-o-transform:scale(1.1);transform:scale(1.1)}20%{-webkit-transform:scale(1);-moz-transform:scale(1);-ms-transform:scale(1);-o-transform:scale(1);transform:scale(1)}}@-moz-keyframes pulse{0%{-webkit-transform:scale(1);-moz-transform:scale(1);-ms-transform:scale(1);-o-transform:scale(1);transform:scale(1)}10%{-webkit-transform:scale(1.1);-moz-transform:scale(1.1);-ms-transform:scale(1.1);-o-transform:scale(1.1);transform:scale(1.1)}20%{-webkit-transform:scale(1);-moz-transform:scale(1);-ms-transform:scale(1);-o-transform:scale(1);transform:scale(1)}}@keyframes pulse{0%{-webkit-transform:scale(1);-moz-transform:scale(1);-ms-transform:scale(1);-o-transform:scale(1);transform:scale(1)}10%{-webkit-transform:scale(1.1);-moz-transform:scale(1.1);-ms-transform:scale(1.1);-o-transform:scale(1.1);transform:scale(1.1)}20%{-webkit-transform:scale(1);-moz-transform:scale(1);-ms-transform:scale(1);-o-transform:scale(1);transform:scale(1)}}.dropzone,.dropzone *{box-sizing:border-box}.dropzone{min-height:150px;border:2px solid rgba(0,0,0,.3);background:#fff;padding:20px}.dropzone.dz-clickable{cursor:pointer}.dropzone.dz-clickable *{cursor:default}.dropzone.dz-clickable .dz-message,.dropzone.dz-clickable .dz-message *{cursor:pointer}.dropzone.dz-started .dz-message{display:none}.dropzone.dz-drag-hover{border-style:solid}.dropzone.dz-drag-hover .dz-message{opacity:.5}.dropzone .dz-message{text-align:center;margin:2em 0}.dropzone .dz-message .dz-button{background:none;color:inherit;border:none;padding:0;font:inherit;cursor:pointer;outline:inherit}.dropzone .dz-preview{position:relative;display:inline-block;vertical-align:top;margin:16px;min-height:100px}.dropzone .dz-preview:hover{z-index:1000}.dropzone .dz-preview.dz-file-preview .dz-image{border-radius:20px;background:#999;background:linear-gradient(to bottom,#eee,#ddd)}.dropzone .dz-preview.dz-file-preview .dz-details{opacity:1}.dropzone .dz-preview.dz-image-preview{background:#fff}.dropzone .dz-preview.dz-image-preview .dz-details{-webkit-transition:opacity .2s linear;-moz-transition:opacity .2s linear;-ms-transition:opacity .2s linear;-o-transition:opacity .2s linear;transition:opacity .2s linear}.dropzone .dz-preview .dz-remove{font-size:14px;text-align:center;display:block;cursor:pointer;border:none}.dropzone .dz-preview .dz-remove:hover{text-decoration:underline}.dropzone .dz-preview:hover .dz-details{opacity:1}.dropzone .dz-preview .dz-details{z-index:20;position:absolute;top:0;left:0;opacity:0;font-size:13px;min-width:100%;max-width:100%;padding:2em 1em;text-align:center;color:#000000e6;line-height:150%}.dropzone .dz-preview .dz-details .dz-size{margin-bottom:1em;font-size:16px}.dropzone .dz-preview .dz-details .dz-filename{white-space:nowrap}.dropzone .dz-preview .dz-details .dz-filename:hover span{border:1px solid rgba(200,200,200,.8);background-color:#fffc}.dropzone .dz-preview .dz-details .dz-filename:not(:hover){overflow:hidden;text-overflow:ellipsis}.dropzone .dz-preview .dz-details .dz-filename:not(:hover) span{border:1px solid transparent}.dropzone .dz-preview .dz-details .dz-filename span,.dropzone .dz-preview .dz-details .dz-size span{background-color:#fff6;padding:0 .4em;border-radius:3px}.dropzone .dz-preview:hover .dz-image img{-webkit-transform:scale(1.05,1.05);-moz-transform:scale(1.05,1.05);-ms-transform:scale(1.05,1.05);-o-transform:scale(1.05,1.05);transform:scale(1.05);-webkit-filter:blur(8px);filter:blur(8px)}.dropzone .dz-preview .dz-image{border-radius:20px;overflow:hidden;width:120px;height:120px;position:relative;display:block;z-index:10}.dropzone .dz-preview .dz-image img{display:block}.dropzone .dz-preview.dz-success .dz-success-mark{-webkit-animation:passing-through 3s cubic-bezier(.77,0,.175,1);-moz-animation:passing-through 3s cubic-bezier(.77,0,.175,1);-ms-animation:passing-through 3s cubic-bezier(.77,0,.175,1);-o-animation:passing-through 3s cubic-bezier(.77,0,.175,1);animation:passing-through 3s cubic-bezier(.77,0,.175,1)}.dropzone .dz-preview.dz-error .dz-error-mark{opacity:1;-webkit-animation:slide-in 3s cubic-bezier(.77,0,.175,1);-moz-animation:slide-in 3s cubic-bezier(.77,0,.175,1);-ms-animation:slide-in 3s cubic-bezier(.77,0,.175,1);-o-animation:slide-in 3s cubic-bezier(.77,0,.175,1);animation:slide-in 3s cubic-bezier(.77,0,.175,1)}.dropzone .dz-preview .dz-success-mark,.dropzone .dz-preview .dz-error-mark{pointer-events:none;opacity:0;z-index:500;position:absolute;display:block;top:50%;left:50%;margin-left:-27px;margin-top:-27px}.dropzone .dz-preview .dz-success-mark svg,.dropzone .dz-preview .dz-error-mark svg{display:block;width:54px;height:54px}.dropzone .dz-preview.dz-processing .dz-progress{opacity:1;-webkit-transition:all .2s linear;-moz-transition:all .2s linear;-ms-transition:all .2s linear;-o-transition:all .2s linear;transition:all .2s linear}.dropzone .dz-preview.dz-complete .dz-progress{opacity:0;-webkit-transition:opacity .4s ease-in;-moz-transition:opacity .4s ease-in;-ms-transition:opacity .4s ease-in;-o-transition:opacity .4s ease-in;transition:opacity .4s ease-in}.dropzone .dz-preview:not(.dz-processing) .dz-progress{-webkit-animation:pulse 6s ease infinite;-moz-animation:pulse 6s ease infinite;-ms-animation:pulse 6s ease infinite;-o-animation:pulse 6s ease infinite;animation:pulse 6s ease infinite}.dropzone .dz-preview .dz-progress{opacity:1;z-index:1000;pointer-events:none;position:absolute;height:16px;left:50%;top:50%;margin-top:-8px;width:80px;margin-left:-40px;background:#ffffffe6;-webkit-transform:scale(1);border-radius:8px;overflow:hidden}.dropzone .dz-preview .dz-progress .dz-upload{background:#333;background:linear-gradient(to bottom,#666,#444);position:absolute;top:0;left:0;bottom:0;width:0;-webkit-transition:width .3s ease-in-out;-moz-transition:width .3s ease-in-out;-ms-transition:width .3s ease-in-out;-o-transition:width .3s ease-in-out;transition:width .3s ease-in-out}.dropzone .dz-preview.dz-error .dz-error-message{display:block}.dropzone .dz-preview.dz-error:hover .dz-error-message{opacity:1;pointer-events:auto}.dropzone .dz-preview .dz-error-message{pointer-events:none;z-index:1000;position:absolute;display:block;display:none;opacity:0;-webkit-transition:opacity .3s ease;-moz-transition:opacity .3s ease;-ms-transition:opacity .3s ease;-o-transition:opacity .3s ease;transition:opacity .3s ease;border-radius:8px;font-size:13px;top:130px;left:-10px;width:140px;background:#be2626;background:linear-gradient(to bottom,#be2626,#a92222);padding:.5em 1.2em;color:#fff}.dropzone .dz-preview .dz-error-message:after{content:"";position:absolute;top:-6px;left:64px;width:0;height:0;border-left:6px solid transparent;border-right:6px solid transparent;border-bottom:6px solid #be2626}
`],encapsulation:2,changeDetection:1})}return O})(),Po=(()=>{class O{static \u0275fac=function(U){return new(U||O)};static \u0275mod=fi({type:O});static \u0275inj=Ar({imports:[MI,MI]})}return O})();var ml={url:"https://httpbin.org/post",maxFilesize:50,acceptedFiles:"image/*"},Ro=(()=>{class O{constructor(){this.type="component",this.disabled=false,this.config={clickable:true,maxFiles:1,autoReset:null,errorReset:null,cancelReset:null};}toggleType(){this.type=this.type==="component"?"directive":"component";}toggleDisabled(){this.disabled=!this.disabled;}toggleAutoReset(){this.config.autoReset=this.config.autoReset?null:5e3,this.config.errorReset=this.config.errorReset?null:5e3,this.config.cancelReset=this.config.cancelReset?null:5e3;}toggleMultiUpload(){this.config.maxFiles=this.config.maxFiles?0:1;}toggleClickAction(){this.config.clickable=!this.config.clickable;}resetDropzoneUploads(){this.type==="directive"&&this.directiveRef?this.directiveRef.reset():this.type==="component"&&this.componentRef&&this.componentRef.directiveRef&&this.componentRef.directiveRef.reset();}onUploadInit(E){console.log("onUploadInit:",E);}onUploadError(E){console.log("onUploadError:",E);}onUploadSuccess(E){console.log("onUploadSuccess:",E);}static{this.\u0275fac=function(U){return new(U||O)};}static{this.\u0275cmp=$_({type:O,selectors:[["app-file-upload"]],viewQuery:function(U,r){if(U&1&&ED(pi,5)(ci,5),U&2){let v;cN(v=uN())&&(r.componentRef=v.first),cN(v=uN())&&(r.directiveRef=v.first);}},features:[qN([{provide:Di,useValue:ml}])],decls:3,vars:2,consts:[[1,"cardWithShadow","mb-0!"],[3,"error","success","config","message"]],template:function(U,r){U&1&&(ya(0,"mat-card",0)(1,"mat-card-content")(2,"dropzone",1),mD("error",function(a){return r.onUploadError(a)})("success",function(a){return r.onUploadSuccess(a)}),nf()()()),U&2&&(sS(2),aD("config",r.config)("message","Click or drag images here to upload"));},dependencies:[Eg,Eb,Db,Vh,Ph,Po,pi],encapsulation:2});}}return O})();var Md=[{path:"forms-elements",children:[{path:"autocomplete",component:jr,data:{title:"Autocomplete",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Autocomplete"}]}},{path:"button",component:rn,data:{title:"Button",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Button"}]}},{path:"checkbox",component:pn,data:{title:"Checkbox",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Checkbox"}]}},{path:"radio",component:gn,data:{title:"Radio Button",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Radio Button"}]}},{path:"datepicker",component:Bn,data:{title:"Datepicker",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Datepicker"}]}}]},{path:"",children:[{path:"form-layouts",component:uo,data:{title:"Form Layouts",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Form Layouts"}]}},{path:"form-horizontal",component:Xn,data:{title:"Form Horizontal",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Form Horizontal"}]}},{path:"form-vertical",component:Co,data:{title:"Form Vertical",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Form Vertical"}]}},{path:"form-wizard",component:wo,data:{title:"Form Wizard",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Form Wizard"}]}},{path:"form-toastr",component:ko,data:{title:"Form Toastr",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Form Toastr"}]}},{path:"form-editor",component:Fo,data:{title:"Form Editor",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Form Editor"}]}},{path:"file-upload",component:Ro,data:{title:"File Upload",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"File Upload"}]}}]}];
export{Md as FormsRoutes};