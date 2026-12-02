

import rhinoscriptsyntax as rs
import scriptcontext as sc
import math

import System
import System.Collections.Generic
import Rhino

import math
import sys


from fractions import Fraction
from decimal import Decimal

def DetailNumber():


    #Uses embedded text with attributes to define the scale factor
    rs.MessageBox("Select details and text in the same order!", buttons=0, title="DetailScaleFactor")


    #Exit clause
    description=rs.GetObjects("Get Text",filter=4096)
    if description is None:
        return

    




    drawingScaleFactor=[]
    descriptionCount=[]

    #description count
    for i in description:
        descriptionCount.append(i)




    print(len(descriptionCount))


    #print(detailGet)
    for i in descriptionCount:

        #Convert to Guid
        detailObj=sc.doc.Objects.FindId(i)

        #print(detailObj)

        #DetailGeometry Class
        #viewport=detailObj.DetailGeometry.PageToModelRatio
        #print(viewport)

        #test=detailObj.PageToModelRatio

        #FUTURE: Make it to where if the scale factor is not a normal one, it outputs text, "SCALED"

        for i in range(1,len(descriptionCount)+1,1):


            field="0" + str(i)
            print(descriptionCount.count)
            print(field)
            drawingScaleFactor.append(field)

        

    #print(description)
    for i,j in zip(description,drawingScaleFactor):
    
        print(j)
        rs.SetUserText(i, "DETAIL#", j)
        

if __name__ =="__main__":
    DetailNumber()


