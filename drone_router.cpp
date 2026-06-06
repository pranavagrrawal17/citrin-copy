
#include <iostream>
#include <string>
#include <vector>
#include <cmath>
#include <sstream>
#include <algorithm>
#include <numeric>
#include <json/json.h>

using namespace std;

const double BATT = 500.0, CR = 2.0, EPS = 1e-9;

struct NFZ {
    string shape;
    double cx, cy, r;           // circle
    double x0, y0, x1, y1;     // rectangle corners (min/max)
    double ts, te;
};

struct Del { string id; double x, y, w, dl; };
struct CS  { double x, y; };

struct Step {
    double x, y, t;
    string act;
    vector<string> pids;
    string did;
};

double D(double ax,double ay,double bx,double by){ return hypot(bx-ax,by-ay); }

// Parametric segment-NFZ intersection in [0, |AB|]; returns {-1,-1} if none
pair<double,double> segNFZ(double ax,double ay,double bx,double by,const NFZ& n){
    double dx=bx-ax,dy=by-ay,l=D(ax,ay,bx,by);
    if(l<EPS) return {-1,-1};
    double ux=dx/l,uy=dy/l;
    if(n.shape=="circle"){
        double fx=ax-n.cx,fy=ay-n.cy;
        double b=2*(fx*ux+fy*uy),c=fx*fx+fy*fy-n.r*n.r;
        double disc=b*b-4*c;
        if(disc<0) return {-1,-1};
        double sq=sqrt(disc),s1=max(0.0,(-b-sq)/2),s2=min(l,(-b+sq)/2);
        return s1>s2+EPS ? make_pair(-1.0,-1.0):make_pair(s1,s2);
    } else {
        double tmin=0,tmax=l;
        if(abs(ux)>EPS){double t1=(n.x0-ax)/ux,t2=(n.x1-ax)/ux;if(t1>t2)swap(t1,t2);tmin=max(tmin,t1);tmax=min(tmax,t2);}
        else if(ax<n.x0||ax>n.x1) return {-1,-1};
        if(abs(uy)>EPS){double t1=(n.y0-ay)/uy,t2=(n.y1-ay)/uy;if(t1>t2)swap(t1,t2);tmin=max(tmin,t1);tmax=min(tmax,t2);}
        else if(ay<n.y0||ay>n.y1) return {-1,-1};
        return tmin>tmax+EPS ? make_pair(-1.0,-1.0):make_pair(tmin,tmax);
    }
}

// First temporal conflict on segment from A->B departing at t0
// Returns {s_conflict, nfz_T_end} or {-1,-1}
pair<double,double> firstBlock(double ax,double ay,double bx,double by,double t0,const vector<NFZ>& nfzs){
    double es=1e18,wu=-1;
    for(const auto& n:nfzs){
        auto [si,so]=segNFZ(ax,ay,bx,by,n);
        if(si<0) continue;
        double te=t0+si,td=t0+so;
        if(te>=n.te-EPS||td<=n.ts+EPS) continue;
        if(si<es){es=si;wu=n.te;}
    }
    return es<1e17 ? make_pair(es,wu):make_pair(-1.0,-1.0);
}

bool isClear(double ax,double ay,double bx,double by,double t0,const vector<NFZ>& nfzs){
    return firstBlock(ax,ay,bx,by,t0,nfzs).first<0;
}

// Travel from (ax,ay) to (bx,by) starting at t0.
// Adds WAYPOINT or WAIT steps. Returns arrival time.
double goTo(double ax,double ay,double bx,double by,double t0,const vector<NFZ>& nfzs,vector<Step>& steps){
    double cx=ax,cy=ay,ct=t0;
    for(int it=0;it<600;it++){
        double rem=D(cx,cy,bx,by);
        if(rem<EPS) break;
        auto [sc,wu]=firstBlock(cx,cy,bx,by,ct,nfzs);
        if(sc<0){ct+=rem;break;}

        // Find blocking NFZ index
        double es=1e18; int bi=-1;
        for(int i=0;i<(int)nfzs.size();i++){
            auto [si,so]=segNFZ(cx,cy,bx,by,nfzs[i]);
            if(si<0) continue;
            double te=ct+si,td=ct+so;
            if(te>=nfzs[i].te-EPS||td<=nfzs[i].ts+EPS) continue;
            if(si<es){es=si;bi=i;}
        }

        bool detoured=false;
        if(bi>=0){
            const auto& bn=nfzs[bi];
            double dx=bx-cx,dy=by-cy,l=D(cx,cy,bx,by);
            double pn_x=-dy/l,pn_y=dx/l;
            double wx1,wy1,wx2,wy2;
            if(bn.shape=="circle"){
                double r=bn.r+2.0;
                wx1=bn.cx+pn_x*r; wy1=bn.cy+pn_y*r;
                wx2=bn.cx-pn_x*r; wy2=bn.cy-pn_y*r;
            } else {
                // Use best rectangle corner
                double clr=2.0;
                double cs[4][2]={{bn.x0-clr,bn.y0-clr},{bn.x1+clr,bn.y0-clr},
                                 {bn.x1+clr,bn.y1+clr},{bn.x0-clr,bn.y1+clr}};
                double bd=1e18;
                wx1=cx;wy1=cy;
                for(auto& cc:cs){double d=D(cx,cy,cc[0],cc[1])+D(cc[0],cc[1],bx,by);if(d<bd){bd=d;wx1=cc[0];wy1=cc[1];}}
                wx2=wx1;wy2=wy1;
            }
            double t1=ct+D(cx,cy,wx1,wy1),t2=ct+D(cx,cy,wx2,wy2);
            bool ok1=isClear(cx,cy,wx1,wy1,ct,nfzs)&&isClear(wx1,wy1,bx,by,t1,nfzs);
            bool ok2=isClear(cx,cy,wx2,wy2,ct,nfzs)&&isClear(wx2,wy2,bx,by,t2,nfzs);
            if(ok1||ok2){
                double wptx,wpty,twpt;
                if(ok1&&ok2){
                    if(D(cx,cy,wx1,wy1)+D(wx1,wy1,bx,by)<=D(cx,cy,wx2,wy2)+D(wx2,wy2,bx,by))
                        {wptx=wx1;wpty=wy1;twpt=t1;}
                    else{wptx=wx2;wpty=wy2;twpt=t2;}
                } else if(ok1){wptx=wx1;wpty=wy1;twpt=t1;}
                else{wptx=wx2;wpty=wy2;twpt=t2;}
                steps.push_back({wptx,wpty,twpt,"WAYPOINT",{},""});
                cx=wptx;cy=wpty;ct=twpt;
                detoured=true;
            }
        }
        if(!detoured){
            // Fall back: wait at NFZ entry
            double l=D(cx,cy,bx,by);
            if(sc>EPS){cx+=(bx-cx)/l*sc;cy+=(by-cy)/l*sc;ct+=sc;}
            if(wu>ct+EPS){steps.push_back({cx,cy,ct,"WAIT",{},""});ct=wu;}
        }
    }
    return ct;
}

int main(){
    ios::sync_with_stdio(false);cin.tie(nullptr);
    string in_str((istreambuf_iterator<char>(cin)),istreambuf_iterator<char>());
    Json::Value data; Json::CharReaderBuilder rb; string errs;
    istringstream iss(in_str); Json::parseFromStream(rb,iss,data,&errs);

    double mapW=data["map_size"][0].asDouble(),mapH=data["map_size"][1].asDouble();
    double WX=mapW/2,WY=mapH/2;

    vector<NFZ> nfzs;
    for(const auto& n:data.get("no_fly_zones",Json::Value(Json::arrayValue))){
        NFZ nfz; nfz.shape=n["shape"].asString();
        nfz.ts=n["T_start"].asDouble(); nfz.te=n["T_end"].asDouble();
        if(nfz.shape=="circle"){
            nfz.cx=n["center"][0].asDouble();nfz.cy=n["center"][1].asDouble();nfz.r=n["radius"].asDouble();
        } else {
            nfz.x0=n["corners"][0][0].asDouble();nfz.y0=n["corners"][0][1].asDouble();
            nfz.x1=n["corners"][1][0].asDouble();nfz.y1=n["corners"][1][1].asDouble();
        }
        nfzs.push_back(nfz);
    }

    vector<Del> dels;
    for(const auto& d:data["deliveries"]){
        Del del; del.id=d["id"].asString();
        del.x=d["x"].asDouble();del.y=d["y"].asDouble();
        del.w=d["weight"].asDouble();del.dl=d["deadline"].asDouble();
        dels.push_back(del);
    }

    vector<CS> css;
    for(const auto& c:data.get("charging_stations",Json::Value(Json::arrayValue)))
        css.push_back({c["x"].asDouble(),c["y"].asDouble()});

    int ND=data["drones"].size(),NP=dels.size();

    // Sort deliveries by deadline
    vector<int> sord(NP); iota(sord.begin(),sord.end(),0);
    sort(sord.begin(),sord.end(),[&](int a,int b){return dels[a].dl<dels[b].dl;});

    // Round-robin assignment to drones
    vector<vector<int>> da(ND);
    for(int i=0;i<NP;i++) da[i%ND].push_back(sord[i]);

    Json::Value flight_manifest(Json::arrayValue);

    for(int di=0;di<ND;di++){
        string drone_id=data["drones"][di]["id"].asString();
        double mp=data["drones"][di]["max_payload"].asDouble();

        auto& my=da[di];
        if(my.empty()) continue;

        vector<Step> all;
        double bat=BATT,ct=0;
        vector<bool> done(my.size(),false);

        while(true){
            bool any=false;
            for(bool d:done) if(!d){any=true;break;}
            if(!any) break;

            // Form batch: weight-constrained, deadline-feasible
            vector<int> batch; double bw=0;
            for(int i=0;i<(int)my.size();i++){
                if(done[i]) continue;
                int idx=my[i];
                if(dels[idx].w>mp+EPS){done[i]=true;continue;}
                if(bw+dels[idx].w>mp+EPS) continue;
                double dd=D(WX,WY,dels[idx].x,dels[idx].y);
                if(ct+dd>dels[idx].dl+EPS){done[i]=true;continue;}
                batch.push_back(i); bw+=dels[idx].w;
            }
            if(batch.empty()) break;

            // Nearest-neighbor ordering
            vector<int> ob; vector<bool> vis(batch.size(),false);
            double ox=WX,oy=WY;
            for(int k=0;k<(int)batch.size();k++){
                int best=-1; double bd=1e18;
                for(int j=0;j<(int)batch.size();j++){
                    if(vis[j]) continue;
                    double d=D(ox,oy,dels[my[batch[j]]].x,dels[my[batch[j]]].y);
                    if(d<bd){bd=d;best=j;}
                }
                vis[best]=true; ob.push_back(batch[best]);
                ox=dels[my[ob.back()]].x; oy=dels[my[ob.back()]].y;
            }

            // Energy estimation & trim
            auto calcE=[&](const vector<int>& v){
                double e=0,pay=0,px=WX,py=WY;
                for(int i:v) pay+=dels[my[i]].w;
                for(int i:v){int idx=my[i];double d=D(px,py,dels[idx].x,dels[idx].y);e+=d*(1+pay);pay-=dels[idx].w;px=dels[idx].x;py=dels[idx].y;}
                return e+D(px,py,WX,WY);
            };
            while(!ob.empty()&&bat<calcE(ob)-EPS) ob.pop_back();
            if(ob.empty()){for(int i:batch)done[i]=true;continue;}

            // Recompute total payload for trip
            double fpay=0; for(int i:ob) fpay+=dels[my[i]].w;

            // PICKUP
            Step pu; pu.x=WX;pu.y=WY;pu.t=ct;pu.act="PICKUP";
            for(int i:ob) pu.pids.push_back(dels[my[i]].id);
            all.push_back(pu);

            double fx=WX,fy=WY,ft=ct;

            for(int i:ob){
                int idx=my[i];
                vector<Step> tmp;
                double arr=goTo(fx,fy,dels[idx].x,dels[idx].y,ft,nfzs,tmp);
                double dd=D(fx,fy,dels[idx].x,dels[idx].y);
                double en=dd*(1+fpay);

                if(arr<=dels[idx].dl+EPS&&bat>=en+EPS){
                    for(auto& t:tmp) all.push_back(t);
                    bat-=en;
                    all.push_back({dels[idx].x,dels[idx].y,arr,"DELIVER",{},dels[idx].id});
                    done[i]=true;
                } else {
                    // Skip delivery but still account for energy (carrying weight)
                    if(bat>=en+EPS) bat-=en;
                    // If deadline missed but we didn't mark done, try later? No - deadline is absolute
                    done[i]=true; // can't deliver on time
                }
                fpay-=dels[idx].w;
                fx=dels[idx].x;fy=dels[idx].y;ft=arr;
            }

            // Charging if needed
            double d2w=D(fx,fy,WX,WY);
            if(bat<d2w+EPS){
                int bcs=-1; double bs=1e18;
                for(int si=0;si<(int)css.size();si++){
                    double d1=D(fx,fy,css[si].x,css[si].y);
                    double d2=D(css[si].x,css[si].y,WX,WY);
                    if(bat>=d1+EPS&&d1+d2<bs){bs=d1+d2;bcs=si;}
                }
                if(bcs>=0){
                    vector<Step> tmp;
                    double arr=goTo(fx,fy,css[bcs].x,css[bcs].y,ft,nfzs,tmp);
                    for(auto& t:tmp) all.push_back(t);
                    bat-=D(fx,fy,css[bcs].x,css[bcs].y);
                    fx=css[bcs].x;fy=css[bcs].y;ft=arr;
                    all.push_back({fx,fy,ft,"CHARGE",{},""});
                    double needed=D(fx,fy,WX,WY)+5;
                    double ca=max(0.0,needed-bat),cht=ceil(ca/CR);
                    bat+=cht*CR;ft+=cht;
                    all.push_back({fx,fy,ft,"CHARGE_COMPLETE",{},""});
                }
            }

            // Return to warehouse
            vector<Step> tmp;
            double rarr=goTo(fx,fy,WX,WY,ft,nfzs,tmp);
            for(auto& t:tmp) all.push_back(t);
            bat-=D(fx,fy,WX,WY);
            all.push_back({WX,WY,rarr,"RETURN",{},""});
            ct=rarr; bat=BATT; // recharge at warehouse
        }

        if(!all.empty()){
            Json::Value de; de["drone_id"]=drone_id;
            Json::Value path(Json::arrayValue);
            for(const auto& s:all){
                Json::Value sv;
                sv["x"]=s.x;sv["y"]=s.y;
                sv["t"]=round(s.t*100.0)/100.0;
                sv["action"]=s.act;
                if(s.act=="PICKUP"){
                    Json::Value ids(Json::arrayValue);
                    for(const auto& id:s.pids) ids.append(id);
                    sv["delivery_ids"]=ids;
                } else if(s.act=="DELIVER") sv["delivery_id"]=s.did;
                path.append(sv);
            }
            de["path"]=path; flight_manifest.append(de);
        }
    }

    Json::Value output; output["flight_manifest"]=flight_manifest;
    Json::StreamWriterBuilder wb; wb["indentation"]="";
    cout<<Json::writeString(wb,output)<<endl;
    return 0;
}
