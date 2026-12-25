import { Injectable, inject } from '@angular/core';
import { Title, Meta } from '@angular/platform-browser';
import { DOCUMENT } from '@angular/common';
@Injectable({providedIn:'root'}) export class SeoService {
 private title=inject(Title); private meta=inject(Meta); private document=inject(DOCUMENT);
 setProduct(title:string,description:string,product:{name:string;description:string;price:number;imageUrl?:string|null;stockQuantity?:number}){
  this.set(title,description);
  this.meta.updateTag({property:'og:type',content:'product'});
  if(product.imageUrl)this.meta.updateTag({property:'og:image',content:product.imageUrl});
  const script=this.document.querySelector<HTMLScriptElement>('script[data-roshan-product-schema]') || this.document.createElement('script');
  script.type='application/ld+json'; script.setAttribute('data-roshan-product-schema','true');
  script.textContent=JSON.stringify({'@context':'https://schema.org','@type':'Product',name:product.name,description:product.description,image:product.imageUrl?[product.imageUrl]:undefined,offers:{'@type':'Offer',price:product.price*10,priceCurrency:'IRR',availability:(product.stockQuantity||0)>0?'https://schema.org/InStock':'https://schema.org/OutOfStock',url:this.document.defaultView?.location.href}}).replace(/</g,'\\u003c');
  if(!script.parentNode)this.document.head.appendChild(script);
 }
 set(title:string,description:string){
  this.title.setTitle(title);
  this.meta.updateTag({name:'description',content:description});
  this.meta.updateTag({property:'og:title',content:title});
  this.meta.updateTag({property:'og:description',content:description});
  this.meta.updateTag({property:'og:type',content:'website'});
  const path=this.document.defaultView?.location.pathname || '/';
  const canonicalUrl=`https://roshan.shop${path==='/'?'/':path.replace(/\/$/,'')}`;
  this.meta.updateTag({property:'og:url',content:canonicalUrl});
  let canonical=this.document.querySelector<HTMLLinkElement>('link[rel="canonical"]');
  if(!canonical){canonical=this.document.createElement('link');canonical.rel='canonical';this.document.head.appendChild(canonical);}
  canonical.href=canonicalUrl;
 }
}
