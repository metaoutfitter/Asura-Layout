/*
 * Copyright (c) Meta Platforms, Inc. and affiliates.
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

#pragma once

#include <cstdint>

namespace facebook::yoga {

enum class GridLineType : uint8_t {
  Auto,
  Integer,
  Span,
};

struct GridLine {
  GridLineType type{};
  int32_t integer{};

  constexpr static GridLine auto_() {
    return GridLine{.type = GridLineType::Auto, .integer = 0};
  }

  constexpr static GridLine fromInteger(int32_t value) {
    return GridLine{.type = GridLineType::Integer, .integer = value};
  }

  constexpr static GridLine span(int32_t value) {
    return GridLine{.type = GridLineType::Span, .integer = value};
  }

  constexpr bool isAuto() const { return type == GridLineType::Auto; }
  constexpr bool isInteger() const { return type == GridLineType::Integer; }
  constexpr bool isSpan() const { return type == GridLineType::Span; }

  bool operator==(const GridLine& other) const = default;
};

} // namespace facebook::yoga
