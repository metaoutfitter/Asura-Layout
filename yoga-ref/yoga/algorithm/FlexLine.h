/*
 * Copyright (c) Meta Platforms, Inc. and affiliates.
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

#pragma once

#include <vector>

#include <yoga/Yoga.h>
#include <yoga/node/Node.h>

namespace facebook::yoga {

struct FlexLineRunningLayout {
  float totalFlexGrowFactors{0.0f};
  float totalFlexShrinkScaledFactors{0.0f};
  float remainingFreeSpace{0.0f};
  float mainDim{0.0f};
  float crossDim{0.0f};
};

struct FlexLine {
  const std::vector<yoga::Node*> itemsInFlow{};
  const float sizeConsumed{0.0f};
  const size_t numberOfAutoMargins{0};
  FlexLineRunningLayout layout{};
};

FlexLine calculateFlexLine(
    yoga::Node* node,
    Direction ownerDirection,
    float ownerWidth,
    float mainAxisOwnerSize,
    float availableInnerWidth,
    float availableInnerMainDim,
    Node::LayoutableChildren::Iterator& iterator,
    size_t lineCount);

} // namespace facebook::yoga
