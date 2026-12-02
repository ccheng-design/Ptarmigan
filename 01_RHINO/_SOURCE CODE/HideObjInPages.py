
#! python3

import rhinoscriptsyntax as rs
import scriptcontext as sc
import math

import System
import System.Collections.Generic
import Rhino
import numpy as np


pageview = sc.doc.Views.GetPageViews()

pagenames = []

pageId = []
details = []

for page in pageview:
    names = page.PageName
    detailObjs = page.GetDetailViews()
    Id = page.ActiveViewportID

    for detail in detailObjs:
        detailList = detail.Document
        details.append(detailList)
    
    pagenames.append((names,False))
    details.append(detailObjs)
    print(Id)





checkboxResult = rs.CheckListBox(pagenames,"Layout Names")

vertical_flip = np.flip(checkboxResult, axis=0)

for row in vertical_flip:
    print(row[1])

